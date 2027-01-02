using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

public static class Managed {
 public static string Kind(string name){return Kind(name,null);}
 // Install kind comes from the repository's topics when present: installer, portable,
 // system-tool, disk-image or package. The name switch remains as a fallback for
 // catalogs without topics.
 public static string Kind(string name,string[] topics){
 if(name=="GCenter")return "Self";
 if(topics!=null){
 if(topics.Contains("installer"))return "Setup";
 if(topics.Contains("portable"))return "Portable";
 if(topics.Contains("system-tool"))return "System tool";
 if(topics.Contains("disk-image"))return "Image";
 if(topics.Contains("package"))return "Package";
 }
 switch(name){
 case "GCenter":return "Self";
 case "GTalk":case "Ceprkac":case "Gnyida":case "GBrowser":case "GIDE":case "Behavedr":return "Setup";
 case "DriversGet":case "Benchmark":case "Harmony":case "GVPN":case "TrimKit":return "Portable";
 case "Sentinel":case "SentinelTwo":case "Guardian":case "ScriptKiddieShield":case "NanoAV":case "PasswordRotator":case "GGuard":return "System tool";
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
 return files.FirstOrDefault(a=>a.commit!=null||string.Equals(a.name,name+".zip",StringComparison.OrdinalIgnoreCase)||
 string.Equals(a.name,name+"-"+v+".zip",StringComparison.OrdinalIgnoreCase)||
 (name=="AutoHotkey"&&a.name=="MuteDiscord.ahk")||(name=="Infinity"&&a.name=="Infinity.BS"));
 }
 // Moves the contents of a folder's only subfolder up one level and removes it.
 public static void Unwrap(string folder){
 var dirs=Directory.GetDirectories(folder);
 if(dirs.Length!=1||Directory.GetFiles(folder).Length!=0)return;
 var inner=dirs[0];
 foreach(var d in Directory.GetDirectories(inner))Directory.Move(d,Path.Combine(folder,Path.GetFileName(d)));
 foreach(var f in Directory.GetFiles(inner))File.Move(f,Path.Combine(folder,Path.GetFileName(f)));
 Directory.Delete(inner);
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
 // Git allows names that differ only by letter case; Windows does not. Skip such a twin
 // when its content is identical, and refuse the archive when it differs. Never overwrite.
 if(File.Exists(target)){
 if(SameContent(target,entry))continue;
 throw new InvalidDataException("Archive has different files whose names differ only by letter case: "+entry.FullName);
 }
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
 static bool SameContent(string path,ZipArchiveEntry entry){
 using(var a=File.OpenRead(path)){
 if(a.Length!=entry.Length)return false;
 using(var b=entry.Open()){
 var x=new byte[81920];var y=new byte[81920];int n;
 while((n=a.Read(x,0,x.Length))>0){
 int got=0,m;
 while(got<n&&(m=b.Read(y,got,n-got))>0)got+=m;
 if(got!=n)return false;
 for(int i=0;i<n;i++)if(x[i]!=y[i])return false;
 }
 return b.Read(y,0,1)==0;
 }
 }
 }
 public static string Base(string name){
 return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GCenter","Apps",name);
 }
 public static void Commit(string folder,string id,string version){
 var next=Path.Combine(folder,id+".tmp");var current=Path.Combine(folder,"current.txt");
 File.WriteAllLines(next,new[]{id,version});
 if(File.Exists(current))File.Replace(next,current,null);else File.Move(next,current);
 try{File.AppendAllLines(Path.Combine(folder,"history.txt"),new[]{id+" "+version});}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 // Most recent earlier version whose folder still exists, or null.
 public static string Previous(string folder,out string version){
 version=null;
 string currentVersion,current=Restore(folder,out currentVersion);
 if(current==null)return null;
 string history=Path.Combine(folder,"history.txt");
 if(!File.Exists(history))return null;
 var lines=File.ReadAllLines(history);
 for(int i=lines.Length-1;i>=0;i--){
 var m=Regex.Match(lines[i],@"\A([a-f0-9]{32}) (\S+)\z");
 if(!m.Success||ReleaseVersions.Number(m.Groups[2].Value)==null)continue;
 string path=Path.Combine(folder,m.Groups[1].Value);
 if(string.Equals(path,current,StringComparison.OrdinalIgnoreCase)||!Directory.Exists(path))continue;
 version=m.Groups[2].Value;return path;
 }
 return null;
 }
 // Version folders other than the active one. Empty when the active version cannot be determined.
 public static string[] OldFolders(string folder){
 string version,current=Restore(folder,out version);
 if(current==null||!Directory.Exists(folder))return new string[0];
 return Directory.GetDirectories(folder).Where(d=>Regex.IsMatch(Path.GetFileName(d),@"\A[a-f0-9]{32}\z")&&!string.Equals(d,current,StringComparison.OrdinalIgnoreCase)).ToArray();
 }
 public static int Prune(string folder){
 int count=0;
 foreach(var d in OldFolders(folder)){Directory.Delete(d,true);count++;}
 return count;
 }
 public static long Size(string folder){
 long total=0;
 try{foreach(var f in new DirectoryInfo(folder).EnumerateFiles("*",SearchOption.AllDirectories))total+=f.Length;}catch(IOException){}catch(UnauthorizedAccessException){}
 return total;
 }
 public class Command{public string File,Args;}
 // Identifies the installer technology by its embedded signatures. Returns null when unknown.
 public static string InstallerType(string path){
 if(path.EndsWith(".msi",StringComparison.OrdinalIgnoreCase))return "msi";
 var marks=new[]{new[]{"inno","Inno Setup Setup Data"},new[]{"inno","JR.Inno.Setup"},new[]{"nsis","Nullsoft Install System"},new[]{"nsis","NullsoftInst"},new[]{"burn","WixBurn"}};
 var needles=marks.Select(m=>System.Text.Encoding.ASCII.GetBytes(m[1])).ToArray();
 var buf=new byte[1<<20];int keep=64,have=0,n;
 using(var s=File.OpenRead(path)){
 while((n=s.Read(buf,have,buf.Length-have))>0){
 int len=have+n;
 for(int k=0;k<needles.Length;k++)if(IndexOf(buf,len,needles[k])>=0)return marks[k][0];
 have=Math.Min(keep,len);Buffer.BlockCopy(buf,len-have,buf,0,have);
 }
 }
 return null;
 }
 static int IndexOf(byte[] data,int len,byte[] needle){
 for(int i=0;i<=len-needle.Length;i++){
 int j=0;while(j<needle.Length&&data[i+j]==needle[j])j++;
 if(j==needle.Length)return i;
 }
 return -1;
 }
 // Silent command for an installer. A line Name=arguments in overrideFile replaces detection.
 public static Command Silent(string path,string name,string overrideFile){
 try{
 if(File.Exists(overrideFile))foreach(var line in File.ReadAllLines(overrideFile)){
 int i=line.IndexOf('=');
 if(i>0&&line.Substring(0,i).Trim().Equals(name,StringComparison.OrdinalIgnoreCase))return new Command{File=path,Args=line.Substring(i+1).Trim()};
 }
 }catch(IOException){}catch(UnauthorizedAccessException){}
 switch(InstallerType(path)){
 case "inno":return new Command{File=path,Args="/SP- /VERYSILENT /NORESTART /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS"};
 case "nsis":return new Command{File=path,Args="/S"};
 case "burn":return new Command{File=path,Args="/quiet /norestart"};
 case "msi":return new Command{File="msiexec.exe",Args="/i \"" + path + "\" /qn /norestart"};
 }
 return null;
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
 Retry(()=>File.Move(current,backup));
 try{
 Retry(()=>File.Move(stage,current));
 try{restart(current);}catch{Retry(()=>File.Move(current,stage));throw;}
 }catch{Retry(()=>File.Move(backup,current));throw;}
 return backup;
 }
 // Retries an action while another process (often an antivirus scan of a new executable) holds the file open.
 // Gives up after about 15 seconds or on any other error.
 public static void Retry(Action action){
 for(int i=0;;i++){
 try{action();return;}
 catch(IOException e){
 int code=e.HResult&0xFFFF;
 if((code!=32&&code!=33)||i>=20)throw;
 System.Threading.Thread.Sleep(250+i*50);
 }
 catch(System.ComponentModel.Win32Exception e){
 if((e.NativeErrorCode!=32&&e.NativeErrorCode!=33)||i>=20)throw;
 System.Threading.Thread.Sleep(250+i*50);
 }
 }
 }
}
