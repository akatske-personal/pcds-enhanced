using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

sealed partial class Launcher {
 sealed class Entry {
  public string FileName,Hash;
  public override string ToString(){
   return Path.GetFileName(FileName)+"   ·   "+File.GetLastWriteTime(FileName).ToString("g");
  }
 }
 static ComboBox Files(TableLayoutPanel panel,string title,params string[] dirs){
  Note(panel,title);
  var list=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,DropDownHeight=240};
  panel.Controls.Add(list);
  foreach(var dir in dirs){
   if(!Directory.Exists(dir))continue;
   SafeTree(dir);
   foreach(string path in Directory.GetFiles(dir,"*.json").OrderByDescending(File.GetLastWriteTimeUtc)){
    string name=Path.GetFileName(path);
    if(name.StartsWith(".") || name.Equals("Backup.json",StringComparison.OrdinalIgnoreCase) || name.StartsWith("Backup-",StringComparison.OrdinalIgnoreCase))continue;
    if(dir.EndsWith("\\backups")&&!name.StartsWith("world-"))continue;
    if(!Path.GetExtension(path).Equals(".json",StringComparison.OrdinalIgnoreCase))continue;
    list.Items.Add(new Entry{FileName=path});
   }
  }
  list.SelectedIndexChanged+=(o,e)=>{
   var item=list.SelectedItem as Entry;
   if(item==null)return;
   try{item.Hash=Digest(item.FileName);}
   catch(Exception ex){list.SelectedIndex=-1; MessageBox.Show(panel,ex.Message,"PCDS");}
  };
  return list;
 }
 static Entry Pick(ComboBox list){
  var e=list.SelectedItem as Entry;
  if(e==null || e.Hash==null)throw new IOException(T("choose"));
  Unchanged(e.FileName,e.Hash);
  return e;
 }
 static void Note(TableLayoutPanel panel,string text){
  panel.Controls.Add(new Label{Text=text,AutoSize=true,MaximumSize=new Size(780,0),Margin=new Padding(3,8,3,4),UseMnemonic=false});
 }
 static FlowLayoutPanel Row(TableLayoutPanel panel){
  var row=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,WrapContents=true};
  panel.Controls.Add(row);return row;
 }
 static Button ActionButton(Control row,string key,Action run,bool available){
  var b=new Button{Text=T(key),AutoSize=true,Enabled=available,Padding=new Padding(5,2,5,2)};
  b.Click+=(o,e)=>{
   try{run();}
   catch(Exception ex){
#if LAUNCHER_TEST
    throw new Exception(ex.Message,ex);
#else
    MessageBox.Show(row,ex.Message,T("error"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
#endif
   }
  };
  row.Controls.Add(b);return b;
 }
 static void ShowDone(Form parent,string message){
#if LAUNCHER_TEST
  TestMessages.Add(message);
#else
  MessageBox.Show(parent,message,T("manage"));
#endif
 }
 static bool Confirm(Form parent,string source,string target,string backup){
#if LAUNCHER_TEST
  return TestConfirm;
#else
  return MessageBox.Show(parent,T("safety")+"\n\n"+source+"\n   ↓\n"+target+"\n\n"+T("backup")+"\n"+backup+
   "\n\n"+T("confirm"),"PCDS Enhanced",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
#endif
 }
 void Manage(){
  if(!Idle || !settingsReadable)return;
  try{
   string folder=DataFolder();
   if(folder!=loadedFolder)throw new IOException(T("reload"));
   string rel=SelectedRelative(),world=ManagedWorld(folder,rel);
   if(Below(LocalSaves,folder))throw new IOException(T("separate"));
   Directory.CreateDirectory(folder);
   using(LockFolder(folder)){
    if(ExistingText(Path.Combine(folder,"launcher-settings.json"))!=prefsSource)throw new IOException(T("stale"));
    Directory.CreateDirectory(Path.GetDirectoryName(world));
    using(WorldLock(world))
     using(var dialog=BuildManager(folder,world,LocalSaves))dialog.ShowDialog(this);
   }
   UpdateWorldLabel();
  }catch(Exception e){Error(e);MessageBox.Show(this,e.Message,T("manage"));}
 }
 Form BuildManager(string folder,string world,string local){
  bool exists=File.Exists(world);
  string baseline=exists?Digest(world):null;
  var dialog=new Form{Text=T("manage"),Icon=LauncherIcon,Font=Font,Size=new Size(895,795),MinimumSize=new Size(655,500),
   StartPosition=FormStartPosition.CenterParent,BackColor=Color.White};
  var panel=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16),ColumnCount=1,AutoScroll=true};
  panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));dialog.Controls.Add(panel);
  Note(panel,T("serverWorld")+"  ·  "+world);
  panel.Controls[0].Font=new Font(Font,FontStyle.Bold);
  var pts=Files(panel,T("points"),PointDir(world),Path.Combine(Path.GetDirectoryName(world),"backups"));
  var bar=Row(panel);
  bar.Controls.Add(new Label{Text=T("pointName"),AutoSize=true,Anchor=AnchorStyles.Left});
  var input=new TextBox{Width=190,MaxLength=30};bar.Controls.Add(input);
  Action<string> done=path=>{
   string message=T("verified")+"\n"+path;
   Bind(status,"verified");Append(message);
   ShowDone(dialog,message);
   dialog.Close();
  };
  ActionButton(bar,"create",()=>{
   string dest=PointName(PointDir(world),input.Text);
   NewCopy(world,baseline,dest);done(dest);
  },exists);
  var loadRow=Row(panel);
  ActionButton(loadRow,"fork",()=>{
   var source=Pick(pts);ImportCopy(folder,source.FileName,source.Hash);done(SelectedRelative());
  },pts.Items.Count>0);
  Action<Entry,bool> restore=(source,sync)=>{
   string backup=PointName(PointDir(world),sync?"before-sync":"before-restore");
   if(sync)CheckReturn(world,source.FileName,baseline,source.Hash);
   if(!Confirm(dialog,source.FileName,world,backup))return;
   ReplaceChecked(source.FileName,source.Hash,world,baseline,backup);
   if(sync)Pair(world,source.FileName,source.Hash);
   done(world+"\n"+T("backup")+"\n"+backup);
  };
  ActionButton(loadRow,"restore",()=>restore(Pick(pts),false),exists&&pts.Items.Count>0);
  Note(panel,T("safety"));
  var locals=Files(panel,T("client")+"  ·  "+local,local);
  var info=new Label{AutoSize=true,ForeColor=Color.Teal,Margin=new Padding(3,5,3,6),
   Text=T(locals.Items.Count>0?"chooseLocal":"emptyLocal"),MaximumSize=new Size(780,0)};
  panel.Controls.Add(info);
  var transfer=Row(panel);
  ActionButton(transfer,"pull",()=>{
   LocalIdle();var source=Pick(locals);ImportCopy(folder,source.FileName,source.Hash);done(SelectedRelative());
  },locals.Items.Count>0);
  ActionButton(transfer,"push",()=>{
   LocalIdle();string dest=Path.Combine(local,"Survival-PCDS-"+Stamp()+".json");
#if LAUNCHER_TEST
   if(!TestConfirm)return;
#else
   if(MessageBox.Show(dialog,T("safety")+"\n\n"+world+"\n   ↓\n"+dest,T("push"),MessageBoxButtons.OKCancel,MessageBoxIcon.Warning)!=DialogResult.OK)return;
#endif
   LocalIdle();NewCopy(world,baseline,dest);Pair(world,dest,baseline);done(dest);
  },exists&&Directory.Exists(local));
  Note(panel,T("syncHelp"));
  var syncBar=Row(panel);
  var syncButton=ActionButton(syncBar,"return",()=>{LocalIdle();restore(Pick(locals),true);},exists&&locals.Items.Count>0);
  var replaceButton=ActionButton(syncBar,"replace",()=>{
   LocalIdle();var dest=Pick(locals);
   var direction=TransferState(world,dest.FileName,baseline,dest.Hash);
   if(direction!="unpaired"&&direction!="serverNew")throw new IOException(T(direction));
   string backup=PointName(RecoveryDir(world),Path.GetFileNameWithoutExtension(dest.FileName));
   if(!Confirm(dialog,world,dest.FileName,backup))return;
   ReplaceChecked(world,baseline,dest.FileName,dest.Hash,backup);Pair(world,dest.FileName,baseline);
   done(dest.FileName+"\n"+T("backup")+"\n"+backup);
  },exists&&locals.Items.Count>0);
  syncButton.Enabled=replaceButton.Enabled=false;
  locals.SelectedIndexChanged+=(o,e)=>{
   syncButton.Enabled=replaceButton.Enabled=false;
   info.Text=T("chooseLocal");
   var entry=locals.SelectedItem as Entry;
   if(entry==null||entry.Hash==null||!exists)return;
   try{
    Unchanged(world,baseline);
    string direction=TransferState(world,entry.FileName,baseline,entry.Hash);
    info.Text=T(direction);
    info.ForeColor=direction=="both"?Color.Firebrick:Color.Teal;
    syncButton.Enabled=direction=="clientNew";
    replaceButton.Enabled=direction=="serverNew"||direction=="unpaired";
   }catch(Exception ex){info.Text=ex.Message;}
  };
  var recovery=Files(panel,T("backup")+"  ·  "+RecoveryDir(world),RecoveryDir(world));
  ActionButton(Row(panel),"undo",()=>{
   LocalIdle();var item=Pick(recovery);
   string dest=Path.Combine(local,"Survival-Recovered-"+Stamp()+".json");
   NewCopy(item.FileName,item.Hash,dest);done(dest);
  },Directory.Exists(local)&&recovery.Items.Count>0);
  return dialog;
 }
}
