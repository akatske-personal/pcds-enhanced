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
   Assert(Current=="en"&&Packs.Count==8&&!Packs.ContainsKey("broken"),"language discovery");
   Current="it";Assert(T("start")=="Avvia"&&T("stop")=="Save and stop","fallback");
   Current="en";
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
   LastFolder=folder;LastGame=Path.Combine(Root,"game");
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
   foreach(var c in Packs.Keys.Where(k=>k!="it")){
    Current=c;
    Assert(Packs["en"].Keys.All(k=>Packs[c].ContainsKey(k)&&!String.IsNullOrWhiteSpace(Packs[c][k])),"missing keys "+c);
    using(var ui=new Launcher()){
     Assert(ui.settingsReadable && ui.language.Items.Count==8,"settings "+ui.optionStatus.Text);
     var tabs=ui.Controls.OfType<TabControl>().Single();
     for(int i=0;i<3;i++){tabs.SelectedIndex=i;ui.advanced.Checked=true;Render(ui,c+i);}
     using(var dialog=ui.BuildManager(folder,w,local)) Render(dialog,c+"-manager");
     if(c=="en"){
      using(LockFolder(folder))ui.ImportCopy(folder,backup,orig);
      Assert(ui.worldChoice.Items.Count==2&&Digest(ui.ManagedWorld(folder,ui.SelectedRelative()))==orig,"fork");
     }
     if(c=="en")TestActions(ui,folder,w,local,data);
     Console.WriteLine(c+" OK "+Packs[c].Count);
    }
   }
   Console.WriteLine("PASS");return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
