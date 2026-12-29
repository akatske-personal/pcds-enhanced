using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Text.RegularExpressions;

sealed partial class Launcher {
 internal static bool Reopen;
 static string LastGame,LastFolder;
 static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string LanguageFile=Path.Combine(Root,"language.txt");
 static readonly Dictionary<string,Dictionary<string,string>> Packs=ReadPacks();
 static string Current=ReadLanguage();
 readonly ComboBox language=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=210};
 readonly Button manager=new Button {Text=T("manage")+"…",AutoSize=true};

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
 void AddLanguages(){
  var bar=new FlowLayoutPanel {AutoSize=true,Dock=DockStyle.Top,Padding=new Padding(8,4,0,4)};
  bar.Controls.Add(new Label{Text=T("language"),AutoSize=true,Anchor=AnchorStyles.Left});
  bar.Controls.Add(language);
  Controls.Add(bar);
  var codes=Packs.Keys.OrderBy(x=>x=="en"?0:1).ThenBy(x=>x).ToArray();
  foreach(string c in codes)language.Items.Add(Packs[c]["name"]+" ("+c+")");
  int old=Array.FindIndex(codes,x=>String.Equals(x,Current,StringComparison.OrdinalIgnoreCase));
  language.SelectedIndex=old;
  language.SelectionChangeCommitted+=(o,e)=>{
   if(language.SelectedIndex==old)return;
   if(!Idle || MessageBox.Show(this,T("switch"),"PCDS",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes){
    language.SelectedIndex=old; return;
   }
   try{
    string next=codes[language.SelectedIndex];
    PlainLanguage(LanguageFile);
    string tmp=LanguageFile+"."+Guid.NewGuid().ToString("N");
    File.WriteAllText(tmp,next);
    try{if(File.Exists(LanguageFile))File.Replace(tmp,LanguageFile,null);else File.Move(tmp,LanguageFile);}
    finally{if(File.Exists(tmp))File.Delete(tmp);}
    Current=next;LastGame=game.Text;LastFolder=state.Text;Reopen=true;Close();
   }catch(Exception ex){language.SelectedIndex=old;Error(ex);}
  };
 }
}
