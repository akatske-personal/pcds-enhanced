using System;
using System.IO;
using System.Windows.Forms;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Collections.Generic;

sealed partial class Launcher {
 static bool TestConfirm;
 static List<string> TestMessages=new List<string>();
 static IEnumerable<Control> Descendants(Control c){
  foreach(Control child in c.Controls){yield return child;foreach(Control d in Descendants(child))yield return d;}
 }
 static void TestLiveLanguage(Launcher ui,TabControl tabs){
  var handle=ui.Handle;
  tabs.SelectedIndex=1;
  ui.autosave.Value=123;
  ui.craftRange.Value=2.5m;
  ui.game.Text="unsaved game path";
  ui.log.Text="history";
  ui.code.Text="123456";
  var world=ui.SelectedRelative();
  var file=Path.Combine(Root,"Languages","nl.json");
  File.WriteAllText(file,"{\"name\":\"Nederlands\",\"start\":\"Starten\"}");
  try{
   ui.RefreshLanguages();
   var commit=typeof(ComboBox).GetMethod("OnSelectionChangeCommitted",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
   foreach(string lang in new[]{"de","fr","ru","es","pt-BR","pl","it","tr","zh-CN","zh-TW","ja","ko","nl","en"}){
    ui.language.SelectedIndex=Array.IndexOf(ui.codes,lang);
    commit.Invoke(ui.language,new object[]{EventArgs.Empty});
    Application.DoEvents();
    Assert(ui.Text.Contains("Launcher "+Program.LauncherVersion) && ui.Text.Contains("The Planet Crafter 2.210"),"window version "+lang);
    Assert(Current==lang && ReadLanguage()==lang && ui.start.Text==T("start") && tabs.TabPages[1].Text==T("options"),"live captions "+lang);
    Assert(ui.Handle==handle && tabs.SelectedIndex==1 && ui.advanced.Checked && ui.autosave.Value==123 && ui.game.Text=="unsaved game path","live edits");
    Assert(ui.log.Text=="history" && ui.code.Text=="123456" && ui.SelectedRelative()==world && ui.selectedWorld.Text.Contains(world),"live session");
    Assert(ui.craftRange.Value==2.5m && Descendants(ui).Any(x=>x.Text==T("craftRange")),"range "+lang);
    if(lang=="nl")Assert(ui.start.Text=="Starten" && ui.stop.Text=="Save and stop","late pack");
   }
  }finally{File.Delete(file);ui.RefreshLanguages();}
  Console.WriteLine("Live language changes OK");
 }
 static void TestActions(Launcher ui,string folder,string world,string local,string data){
  local=Path.Combine(Root,"play");Directory.CreateDirectory(local);string target=Path.Combine(local,"Survival-Test.json");
  Action<string,int,bool> click=(key,index,confirm)=>{
   TestConfirm=confirm;
   using(var dlg=ui.BuildManager(folder,world,local)){
    dlg.ShowInTaskbar=false;dlg.Opacity=0;dlg.Show();Application.DoEvents();
    if(index>=0)Descendants(dlg).OfType<ComboBox>().ElementAt(index).SelectedIndex=0;
    var b=Descendants(dlg).OfType<Button>().Single(x=>x.Text==T(key));
    Assert(b.Enabled,key);int previous=TestMessages.Count;b.PerformClick();
    Assert(TestMessages.Count==previous+(confirm?1:0),"action "+key);
   }
  };
  string first=Digest(world);
  File.WriteAllText(target,data.Replace("Test","Original"));
  string original=Digest(target);
  click("replace",1,false);Assert(Digest(target)==original,"cancel");
  click("replace",1,true);Assert(Digest(target)==first,"replace");
  Assert(TransferState(world,target,first,first)=="same","equal");
  File.WriteAllText(target,data.Replace("Test","Client progress"));
  Assert(TransferState(world,target,first,Digest(target))=="clientNew","client");
  click("return",1,true);Assert(Digest(world)==Digest(target),"sync");
  File.WriteAllText(world,data.Replace("Test","Server progress"));
  Assert(TransferState(world,target,Digest(world),Digest(target))=="serverNew","server");
  File.WriteAllText(target,data);
  Assert(TransferState(world,target,Digest(world),Digest(target))=="both","both");
  using(var dlg=ui.BuildManager(folder,world,local)){
   Descendants(dlg).OfType<ComboBox>().ElementAt(1).SelectedIndex=0;
   Assert(Descendants(dlg).OfType<Button>().Where(b=>b.Text==T("return")||b.Text==T("replace")).All(b=>!b.Enabled),"blocked");
  }
  click("create",-1,true);
  click("restore",0,true);
  click("undo",2,true);
  click("push",-1,true);
  Assert(Directory.GetFiles(local,"Survival-*.json").Length==3,"local exports");
  click("fork",0,true);
  click("pull",1,true);
  Assert(ui.worldChoice.Items.Count==4,"worlds");
 }
 static void Assert(bool ok,string name){if(!ok)throw new Exception(name);}
 static void Reject(Action test,string name){
  try{test();}catch(IOException){return;}catch(InvalidDataException){return;}
  throw new Exception(name);
 }
 static void Render(Form f,string file){
  f.ShowInTaskbar=false;f.Opacity=0;f.Show();Application.DoEvents();
  using(var image=new Bitmap(f.ClientSize.Width,f.ClientSize.Height)){
   using(var g=Graphics.FromImage(image))g.Clear(Color.White);
   foreach(Control c in f.Controls)c.DrawToBitmap(image,c.Bounds);
   image.Save(Path.Combine(Root,file+".png"),ImageFormat.Png);
  }
 }
 [STAThread] static int Main(string[] samples){
  try{
   Application.EnableVisualStyles();
   var version=System.Diagnostics.FileVersionInfo.GetVersionInfo(Application.ExecutablePath);
   Assert(version.FileVersion==Program.BuildVersion && version.ProductVersion==Program.LauncherVersion,"launcher version metadata");
   Assert(LauncherIcon!=null,"application icon");
   Assert(Current=="en"&&Packs.Count==14&&!Packs.ContainsKey("broken"),"language discovery");
   Current="sv";Assert(T("start")=="Starta"&&T("stop")=="Save and stop","fallback");
   Current="en";
   string options=Path.Combine(Root,"range"),rules=Path.Combine(options,"rules.json");
   Directory.CreateDirectory(options);
   using(var ui=new Launcher(Path.Combine(Root,"game"),options)){
    ui.ShowInTaskbar=false;ui.Opacity=0;ui.Show();
    ui.Controls.OfType<TabControl>().Single().SelectedIndex=1;Application.DoEvents();
    Assert(!ui.advanced.Checked && ui.craftRange.Visible && ui.craftRange.Value==1m,"general default");
    ui.applyOptions.PerformClick();
    Assert(!ReadObject(File.ReadAllText(rules)).ContainsKey("crafting"),"legacy default");
    File.WriteAllText(rules,"{\"crafting\":{\"autoCrafterRange\":1.375},\"rockets\":{\"serverFlight\":true}}");
    ui.reloadOptions.PerformClick();
    Assert(ui.craftRange.Value==1.375m,"fraction");
    ui.craftRange.Value=2.5m;ui.applyOptions.PerformClick();ui.reloadOptions.PerformClick();
    Assert(ui.craftRange.Value==2.5m && Boolean(Group(ReadObject(File.ReadAllText(rules)),"rockets",false),"serverFlight",false),"persist");
    ui.craftRange.Value=1;ui.applyOptions.PerformClick();
    Assert(!ReadObject(File.ReadAllText(rules)).ContainsKey("crafting"),"rollback");
    foreach(string bad in new[]{"0.9","11","true","null","\"2\""}){
     File.WriteAllText(rules,"{\"crafting\":{\"autoCrafterRange\":"+bad+"}}");
     ui.reloadOptions.PerformClick();Assert(!ui.settingsReadable && !ui.applyOptions.Enabled,"reject "+bad);
    }
    Console.WriteLine("General auto-crafter range OK");
   }
   string folder=Path.Combine(Root,"server"),local=Path.Combine(Root,"client");
   Directory.CreateDirectory(folder);Directory.CreateDirectory(local);
   string w=Path.Combine(folder,"world.json"),l=Path.Combine(local,"Survival-Test.json");
   string data="{\"terraTokens\":0}@{\"planetId\":\"Prime\"}@{\"playerPosition\":\"a@|b\"}@{\"gId\":\"test\"}@{\"woIds\":\"\"}@{\"craftedObjects\":1}@@@{\"saveDisplayName\":\"Test\",\"worldSeed\":7}@@";
   File.WriteAllText(w,data);
   foreach(var sample in samples){
    string copy=Path.Combine(Root,"sample.json");
    File.Copy(sample,copy,true);
    InspectSave(copy);Console.WriteLine("Sample layout OK: "+new FileInfo(copy).Length);
    File.Delete(copy);
   }

   string orig=Digest(w);NewCopy(w,orig,l); Pair(w,l,orig);
   Reject(()=>CheckReturn(w,l,orig,orig),"unchanged");
   File.WriteAllText(l,data.Replace("Test","Updated"));
   string after=Digest(l);
   CheckReturn(w,l,orig,after);
   string backup=PointName(PointDir(w),"Alpha");
   ReplaceChecked(l,after,w,orig,backup); Assert(Digest(w)==after&&Digest(backup)==orig,"return");
   Pair(w,l,after);
   File.WriteAllText(l,data);File.WriteAllText(w,data.Replace("Test","Different"));
   Reject(()=>CheckReturn(w,l,Digest(w),orig),"conflict");
   Reject(()=>ReplaceChecked(l,orig,w,after,PointName(PointDir(w),"bad")),"stale target");
   string undo=PointName(RecoveryDir(w),"old");
   ReplaceChecked(w,Digest(w),l,orig,undo);Assert(Digest(undo)==orig&&Digest(l)==Digest(w),"local replacement");
   ReplaceChecked(backup,orig,w,Digest(w),PointName(PointDir(w),"restore"));Assert(Digest(w)==orig,"restore");
   File.WriteAllText(l,"{}");Reject(()=>ReplaceChecked(l,Digest(l),w,orig,PointName(PointDir(w),"bad")),"broken");
   Assert(Digest(w)==orig,"preserved");
   using(WorldLock(w))Reject(()=>WorldLock(w),"world lock");
   using(LockFolder(folder))Reject(()=>LockFolder(folder),"folder lock");
   string snap=w+".snapshot"; File.WriteAllText(snap,"sample");
   try{Digest(w);throw new Exception("snapshot");}catch(InvalidOperationException){}File.Delete(snap);
   File.WriteAllText(l,data);
   foreach(var c in Packs.Keys.Where(k=>k!="sv")){
    Current=c;
    Assert(Packs["en"].Keys.All(k=>Packs[c].ContainsKey(k)&&!String.IsNullOrWhiteSpace(Packs[c][k])),"missing keys "+c);
    using(var ui=new Launcher(Path.Combine(Root,"game"),folder)){
     Assert(ui.settingsReadable && ui.language.Items.Count==14,"settings "+ui.optionStatus.Text);
     var tabs=ui.Controls.OfType<TabControl>().Single();
     for(int i=0;i<3;i++){tabs.SelectedIndex=i;ui.advanced.Checked=true;Render(ui,c+i);}
     using(var dialog=ui.BuildManager(folder,w,local)){
      Assert(ui.Icon==LauncherIcon && dialog.Icon==LauncherIcon,"window icons "+c);
      Render(dialog,c+"-manager");
     }
     if(c=="en"){
      using(LockFolder(folder))ui.ImportCopy(folder,backup,orig);
      Assert(ui.worldChoice.Items.Count==2&&Digest(ui.ManagedWorld(folder,ui.SelectedRelative()))==orig,"fork");
     }
     if(c=="en")TestLiveLanguage(ui,tabs);
     if(c=="en")TestActions(ui,folder,w,local,data);
     Console.WriteLine(c+" OK "+Packs[c].Count);
    }
   }
   Console.WriteLine("PASS");return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
