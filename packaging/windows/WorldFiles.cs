using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Globalization;

sealed partial class Launcher {
 static readonly string LocalSaves=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
  "AppData","LocalLow","MijuGames","Planet Crafter");
 static string Stamp(){return DateTime.UtcNow.ToString("yyyyMMdd-HHmmss",CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N").Substring(0,8);}
 static string ShortName(string value) {
  string s=Regex.Replace(value,@"[^\p{L}\p{N}_ -]","-").Trim();
  return s.Substring(0,Math.Min(30,s.Length)).Trim();
 }
 static void LocalIdle(){
  foreach(var proc in Process.GetProcessesByName("Planet Crafter"))using(proc)throw new IOException(T("blocked"));
 }
 static void SafeTree(string path){
  if(path.StartsWith(@"\\") || !Path.IsPathRooted(path))throw new IOException(T("local"));
  for(var d=new DirectoryInfo(path);d!=null;d=d.Parent)PlainPath(d.FullName);
 }
 static void SafeSave(string file){
  SafeTree(Path.GetDirectoryName(file)); PlainPath(file); CheckSnapshot(file);
  if(!file.EndsWith(".json",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException(T("invalidSave"));
 }
 static FileStream WorldLock(string path){
  SafeSave(path); PlainPath(path+".lock");
  return new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
 }
 // The game separates sections with @ and records with | outside JSON strings.
 static string InspectSave(string path){
  SafeSave(path);
  const int cap=128*1024*1024;
  string s=ExistingText(path,cap);
  if(String.IsNullOrEmpty(s))throw new InvalidDataException(T("invalidSave"));
  bool quoted=false;
  int start=0,section=0;
  string seed=null;
  var counts=new int[10];
  string[] markers={"terraTokens","planetId","playerPosition","gId","woIds","craftedObjects","stringId","stringId","saveDisplayName","owner"};
  var parser=Json();parser.MaxJsonLength=cap;
  for(int i=0;i<s.Length;i++){
   char c=s[i];
   if(quoted && c=='\\'){i++;continue;}
   if(c=='"'){quoted=!quoted;continue;}
   if(quoted || (c!='@' && c!='|'))continue;
   if(section>=10)throw new InvalidDataException(T("invalidSave"));
   string record=s.Substring(start,i-start).Trim();
   if(record.Length>0){
    var obj=parser.DeserializeObject(record) as Dictionary<string,object>;
    if(obj==null || !obj.ContainsKey(markers[section]))throw new InvalidDataException(T("invalidSave")+" #"+section);
    if(section==8)seed=Convert.ToString(Value(obj,"worldSeed",""),CultureInfo.InvariantCulture);
    counts[section]++;
   }
   if(c=='@')section++;
   start=i+1;
  }
  if(quoted || section<9 || s.Substring(start).Trim().Length!=0 || counts[0]!=1 ||
     counts[1]<1 || counts[8]!=1)throw new InvalidDataException(T("invalidSave"));
  return seed;
 }
 static string Digest(string path){
  SafeSave(path);
  return FileHash(path);
 }
 static void Unchanged(string path,string expected){
  if(Digest(path)!=expected)throw new IOException(T("changedFile")+" "+path);
 }
 static string PointDir(string world){return Path.Combine(Path.GetDirectoryName(world),"checkpoints");}
 static string RecoveryDir(string world){return Path.Combine(Path.GetDirectoryName(world),"local-recovery");}
 static string PointName(string dir,string name){
  return Path.Combine(dir,Stamp()+"-"+ShortName(name)+".json");
 }
 // Only publish fully copied files. Destination must not exist.
 static void NewCopy(string source,string hash,string target){
  SafeSave(target);Unchanged(source,hash);
  if(File.Exists(target))throw new IOException(T("changedFile"));
  Directory.CreateDirectory(Path.GetDirectoryName(target));
  string temp=Path.Combine(Path.GetDirectoryName(target),".pcds-"+Guid.NewGuid().ToString("N")+".json");
  bool created=false;
  try {
  using(var input=File.OpenRead(source))
  using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   created=true;input.CopyTo(output);output.Flush(true);
  }
   Unchanged(temp,hash); InspectSave(temp);Unchanged(source,hash);
   if(Below(target,LocalSaves))LocalIdle();
   File.Move(temp,target);
  }finally{if(created&&File.Exists(temp))File.Delete(temp);}
 }
 static string PairFile(string world,string local){
  string id=BytesHash(Encoding.UTF8.GetBytes(Path.GetFullPath(local).ToUpperInvariant()));
  return Path.Combine(Path.GetDirectoryName(world),"transfers",id+".json");
 }
 static void Pair(string world,string local,string hash){
  Unchanged(world,hash);Unchanged(local,hash);
  string path=PairFile(world,local);SafeTree(Path.GetDirectoryName(path));
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  AtomicConfig(path,ExistingText(path),new Dictionary<string,object>{{"base",hash},{"world",world},{"local",local}});
 }
 static string TransferState(string world,string local,string serverHash,string localHash){
  string path=PairFile(world,local);SafeTree(Path.GetDirectoryName(path));
  var link=ReadObject(ExistingText(path));
  var original=Value(link,"base",null) as string;
  if(original==null || !Object.Equals(Value(link,"world",null),world) ||
     !Object.Equals(Value(link,"local",null),local))return "unpaired";
  if(serverHash==localHash)return "same";
  if(original==serverHash)return "clientNew";
  return original==localHash?"serverNew":"both";
 }
 static void CheckReturn(string world,string local,string serverHash,string localHash){
  string path=PairFile(world,local);SafeTree(Path.GetDirectoryName(path));
  var link=ReadObject(ExistingText(path));
  if(!Object.Equals(Value(link,"base",null),serverHash) ||
     !Object.Equals(Value(link,"world",null),world) || !Object.Equals(Value(link,"local",null),local))
   throw new IOException(T("diverged"));
  Unchanged(world,serverHash); Unchanged(local,localHash);
  if(serverHash==localHash)throw new IOException(T("unchanged"));
  string key=InspectSave(world);
  if(String.IsNullOrEmpty(key)||key!=InspectSave(local))throw new IOException(T("diverged"));
 }
 // A checked backup precedes replacement. File.Replace also preserves the exact displaced file.
 static void ReplaceChecked(string source,string fromHash,string target,string oldHash,string backup){
  SafeSave(source); SafeSave(target); SafeSave(backup);
  if(String.Equals(source,target,StringComparison.OrdinalIgnoreCase))throw new IOException(T("separate"));
  Unchanged(target,oldHash); Unchanged(source,fromHash);
  InspectSave(source); InspectSave(target);
  string stage=Path.Combine(Path.GetDirectoryName(target),".pcds-"+Guid.NewGuid().ToString("N")+".json");
  NewCopy(source,fromHash,stage);
  try{
   NewCopy(target,oldHash,backup);
   Unchanged(backup,oldHash); Unchanged(source,fromHash); Unchanged(stage,fromHash);
   LocalIdle(); Unchanged(target,oldHash);
   string displaced=backup+".previous";
   File.Replace(stage,target,displaced);
   if(FileHash(displaced)!=oldHash || FileHash(target)!=fromHash)
    throw new IOException(T("changedFile")+" "+displaced);
   File.Delete(displaced);
  }finally{if(File.Exists(stage))File.Delete(stage);}
 }
 void ImportCopy(string folder,string source,string hash){
  if(Below(source,LocalSaves)){
   LocalIdle();
   if(Below(LocalSaves,folder))throw new IOException(T("separate"));
  }
  string slug="Import-"+ShortName(Path.GetFileNameWithoutExtension(source))+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
  string rel=Path.Combine("worlds",slug,"world.json");
  string dest=Path.Combine(folder,rel);
  if(ExistingText(Path.Combine(folder,"launcher-settings.json"))!=prefsSource)throw new IOException(T("stale"));
  NewCopy(source,hash,dest);
  if(Below(source,LocalSaves))Pair(dest,source,hash);
  SetWorldChoice(folder,rel);
 }
}
