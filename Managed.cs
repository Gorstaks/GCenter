using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

public static class Managed {
 public static string Kind(string name){
 switch(name){
 case "GCenter":return "Self";
 case "GTalk":case "Ceprkac":case "Gnyida":case "GBrowser":case "GIDE":case "Behavedr":return "Setup";
 case "DriversGet":case "Benchmark":case "Harmony":case "GVPN":return "Portable";
 case "Sentinel":case "SentinelTwo":case "Guardian":case "ScriptKiddieShield":case "NanoAV":case "PasswordRotator":return "System tool";
 case "GorstakOS":return "Image";
 default:return "Package";
 }
 }
 public static Asset Pick(string name,Latest latest){
 string kind=Kind(name);
 if(kind=="Setup")return latest.Setup(name);
 var files=latest.assets.Where(a=>a.Valid(name)).ToArray();
 if(kind=="Image")return null;
 if(kind!="Package")return files.FirstOrDefault(a=>a.name==name+".exe");
 string v=latest.tag_name.TrimStart('v','V');
 return files.FirstOrDefault(a=>string.Equals(a.name,name+".zip",StringComparison.OrdinalIgnoreCase)||
 string.Equals(a.name,name+"-"+v+".zip",StringComparison.OrdinalIgnoreCase)||
 (name=="AutoHotkey"&&a.name=="MuteDiscord.ahk")||(name=="Infinity"&&a.name=="Infinity.BS"));
 }
 public static void Extract(string archive,string folder,Action<string> mark){
 string root=Path.GetFullPath(folder)+Path.DirectorySeparatorChar;
 long remaining=2147483648L;
 using(var zip=ZipFile.OpenRead(archive)){
 if(zip.Entries.Count==0||zip.Entries.Count>20000)throw new InvalidDataException("Unexpected file count.");
 foreach(var entry in zip.Entries){
 var parts=entry.FullName.Replace('\\','/').Split('/');
 if(parts.Any(s=>s==".."||s=="."||s.EndsWith(".")||s.EndsWith(" ")||s.IndexOfAny(Path.GetInvalidFileNameChars())>=0||Regex.IsMatch(s,@"^(CON|PRN|AUX|NUL|COM\d|LPT\d)(\.|$)",RegexOptions.IgnoreCase)))throw new InvalidDataException("Unsafe archive entry.");
 var target=Path.GetFullPath(Path.Combine(folder,entry.FullName));
 if(!target.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Invalid package path.");
 if(entry.Name.Length==0){Directory.CreateDirectory(target);continue;}
 if(entry.Length>remaining)throw new InvalidDataException("Package exceeds 2 GB.");
 Directory.CreateDirectory(Path.GetDirectoryName(target));
 using(var input=entry.Open())
 using(var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
 var buf=new byte[81920];int n;
 while((n=input.Read(buf,0,buf.Length))>0){
 if((remaining-=n)<0)throw new InvalidDataException("Package exceeds 2 GB.");
 output.Write(buf,0,n);
 }
 if(output.Length!=entry.Length)throw new InvalidDataException("Incomplete archive entry.");
 }
 mark(target);
 }}
 }
 public static string Base(string name){
 return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GCenter","Apps",name);
 }
 public static void Commit(string folder,string id,string version){
 var next=Path.Combine(folder,id+".tmp");var current=Path.Combine(folder,"current.txt");
 File.WriteAllLines(next,new[]{id,version});
 if(File.Exists(current))File.Replace(next,current,null);else File.Move(next,current);
 }
 public static string Restore(string folder,out string version){
 version=null;
 string file=Path.Combine(folder,"current.txt");
 if(!File.Exists(file))return null;
 var lines=File.ReadAllLines(file);
 if(lines.Length!=2||!Regex.IsMatch(lines[0],@"\A[a-f0-9]{32}\z")||ReleaseVersions.Number(lines[1])==null)return null;
 var path=Path.Combine(folder,lines[0]);
 if(!Directory.Exists(path)||!Directory.EnumerateFileSystemEntries(path).Any())return null;
 version=lines[1];return path;
 }
 public static string ReplaceBuild(string current,string stage,Action<string> restart){
 string backup=current+"."+Guid.NewGuid().ToString("N")+".bak";
 File.Move(current,backup);
 try{
 File.Move(stage,current);
 try{restart(current);}catch{File.Move(current,stage);throw;}
 }catch{File.Move(backup,current);throw;}
 return backup;
 }
}
