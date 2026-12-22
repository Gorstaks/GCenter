using System;
using System.IO;
using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Threading;
partial class Center {
 [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out] ulong[] data);
 static ulong lastTotal,lastIdle;
 static void Monitor(){
 ulong idle,k,u;
 string cpu="Sampling CPU";
 if(GetSystemTimes(out idle,out k,out u)){
 if(lastTotal>0 && k+u>lastTotal)cpu=string.Format("CPU  {0:0}%",100.0*(1.0-(double)(idle-lastIdle)/(k+u-lastTotal)));
 lastTotal=k+u;lastIdle=idle;
 }
 ulong[] mem=new ulong[8];mem[0]=64;
 if(GlobalMemoryStatusEx(mem))cpu+=string.Format("      RAM  {0:0.0} / {1:0.0} GB",(mem[1]-mem[2])/1073741824d,mem[1]/1073741824d);
 try{var disk=new DriveInfo(Path.GetPathRoot(root));cpu+=string.Format("      {0}  {1:0.0} GB free",disk.Name,disk.AvailableFreeSpace/1073741824d);}catch(IOException){}
 Get<TextBlock>("Vitals").Text=cpu;
 }
 static void Detect(Project p){
 string name=p.Name=="GTalk"?"GTalk Flutter":p.Name;
 if(p.Target!=null)p.Package=FileVersionInfo.GetVersionInfo(p.Target).ProductVersion;
 foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
 foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32}){
 try{
 using(var h=RegistryKey.OpenBaseKey(hive,view))
 using(var apps=h.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall")){
 if(apps==null)continue;
 foreach(string id in apps.GetSubKeyNames()){
 using(var key=apps.OpenSubKey(id)){
 if(key==null)continue;
 var title=key.GetValue("DisplayName","").ToString();
 if(!Removal.TitleMatches(title,name)&&!Removal.TitleMatches(title,p.Name))continue;
 if(p.Kind!=null&&p.Kind!="Setup"&&!System.Text.RegularExpressions.Regex.IsMatch(key.GetValue("Publisher","").ToString(),@"^Gorstaks?\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase))continue;
 string v=key.GetValue("DisplayVersion","unknown").ToString();
 if(string.IsNullOrWhiteSpace(v))v="unknown";
 if(p.Installed!=null && (ReleaseVersions.Number(v)==null||ReleaseVersions.Number(v)<=ReleaseVersions.Number(p.Installed)))continue;
 p.Installed=v;
 p.Uninstall=key.GetValue("UninstallString") as string;
 string location=key.GetValue("InstallLocation","").ToString().Trim('"');
 p.App=null;
 if(Path.IsPathRooted(location)&&!location.StartsWith(@"\\")){
 string exe=Path.Combine(location,p.Name+".exe");if(File.Exists(exe))p.App=exe;
 }
 }}}
 }catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}catch(IOException){}
 }
 p.Status=p.Installed==null?"Release unknown":"Installed";
 p.Action=p.Target!=null&&(p.Status=="Install"||p.Status=="Update")?p.Status:null;
 }
}


