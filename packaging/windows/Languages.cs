using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Text.RegularExpressions;

sealed partial class Launcher {
 static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string LanguageFile=Path.Combine(Root,"language.txt");
 static volatile Dictionary<string,Dictionary<string,string>> Packs=ReadPacks();
 static volatile string Current=ReadLanguage();
 readonly ComboBox language=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=210};
 readonly Button manager=new Button {AutoSize=true};

 static Dictionary<string,string> Decode(string json) {
  var d=Json().Deserialize<Dictionary<string,string>>(json);
  string name;
  if(d==null || !d.TryGetValue("name",out name) || String.IsNullOrWhiteSpace(name) || name.Length>60 ||
     d.Any(pair=>pair.Value==null || pair.Value.Length>2048)) throw new InvalidDataException();
  return d;
 }
 static Dictionary<string,Dictionary<string,string>> ReadPacks() {
  var packs=new Dictionary<string,Dictionary<string,string>>(StringComparer.OrdinalIgnoreCase);
  var assembly=typeof(Launcher).Assembly;
  foreach(string resource in assembly.GetManifestResourceNames().Where(s=>s.EndsWith(".json"))) {
   using(var reader=new StreamReader(assembly.GetManifestResourceStream(resource),Encoding.UTF8))
    packs.Add(Path.GetFileNameWithoutExtension(resource),Decode(reader.ReadToEnd()));
  }
  var dir=Path.Combine(Root,"Languages");
  try {
   PlainLanguage(dir);
   if(Directory.Exists(dir)) foreach(string file in Directory.GetFiles(dir,"*.json")) {
    try {
     string key=Path.GetFileNameWithoutExtension(file);
     if(!Regex.IsMatch(key,@"^[a-zA-Z]{2,8}(-[a-zA-Z0-9]{1,8})*$") || new FileInfo(file).Length>524288) continue;
     PlainLanguage(file);
     var d=Decode(File.ReadAllText(file,new UTF8Encoding(false,true)));
     if(packs.ContainsKey(key)) {
      foreach(var pair in d)if(!String.IsNullOrWhiteSpace(pair.Value))packs[key][pair.Key]=pair.Value;
     } else packs[key]=d;
    } catch(Exception e){System.Diagnostics.Trace.WriteLine(e.Message);}
   }
  }catch(Exception e){System.Diagnostics.Trace.WriteLine(e.Message);}
  return packs;
 }
 static void PlainLanguage(string path) {
  if((Directory.Exists(path)||File.Exists(path)) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
   throw new IOException(path);
 }
 static string ReadLanguage() {
  try {
   PlainLanguage(LanguageFile);
   if(File.Exists(LanguageFile)&&new FileInfo(LanguageFile).Length<100){
    var key=File.ReadAllText(LanguageFile).Trim();
    if(Packs.ContainsKey(key))return key;
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return "en";
 }
 static string T(string key) {
  string s;
  if(Packs[Current].TryGetValue(key,out s)&&!String.IsNullOrWhiteSpace(s))return s;
  return Packs["en"][key];
 }
 readonly Dictionary<Control,Func<string>> captions=new Dictionary<Control,Func<string>>();
 string[] codes;
 C Bind<C>(C control,string key) where C:Control {
  return Bind(control,()=>T(key));
 }
 C Bind<C>(C control,Func<string> caption) where C:Control {
  captions[control]=caption;
  control.Text=caption();
  return control;
 }
 void ApplyLanguage(){
  SuspendLayout();
  try{
   foreach(var pair in captions) pair.Key.Text=pair.Value();
  }finally{ResumeLayout(true);}
 }
 void RefreshLanguages(){
  var packs=ReadPacks();
  // Keep the active translation usable if its file was removed during this session.
  if(!packs.ContainsKey(Current))packs[Current]=Packs[Current];
  Packs=packs;
  codes=packs.Keys.OrderBy(x=>x=="en"?0:1).ThenBy(x=>x).ToArray();
  var names=codes.Select(c=>packs[c]["name"]+" ("+c+")").ToArray();
  if(!language.Items.Cast<string>().SequenceEqual(names)){
   language.BeginUpdate();
   try{
    language.Items.Clear();
    language.Items.AddRange(names);
    language.SelectedIndex=Array.FindIndex(codes,x=>String.Equals(x,Current,StringComparison.OrdinalIgnoreCase));
   }finally{language.EndUpdate();}
  }
  ApplyLanguage();
 }
 void ChangeLanguage(){
  if(language.SelectedIndex<0)return;
  string next=codes[language.SelectedIndex];
  if(String.Equals(Current,next,StringComparison.OrdinalIgnoreCase))return;
  try{
   PlainLanguage(LanguageFile);
   string tmp=LanguageFile+"."+Guid.NewGuid().ToString("N");
   File.WriteAllText(tmp,next);
   try{if(File.Exists(LanguageFile))File.Replace(tmp,LanguageFile,null);else File.Move(tmp,LanguageFile);}
   finally{if(File.Exists(tmp))File.Delete(tmp);}
  }catch(Exception ex){
   language.SelectedIndex=Array.FindIndex(codes,x=>String.Equals(x,Current,StringComparison.OrdinalIgnoreCase));
   Error(ex);return;
  }
  Current=next;
  ApplyLanguage();
 }
 void AddLanguages(){
  var bar=new FlowLayoutPanel {AutoSize=true,Dock=DockStyle.Top,Padding=new Padding(8,4,0,4)};
  bar.Controls.Add(Bind(new Label{AutoSize=true,Anchor=AnchorStyles.Left},"language"));
  bar.Controls.Add(language);
  Controls.Add(bar);
  RefreshLanguages();
  language.DropDown+=(o,e)=>RefreshLanguages();
  language.SelectionChangeCommitted+=(o,e)=>ChangeLanguage();
 }
}
