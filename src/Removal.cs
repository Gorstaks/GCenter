using System;
using System.IO;
using System.Diagnostics;
using System.Text.RegularExpressions;

public static class Removal {
 // Splits a registry UninstallString into program and arguments without invoking a shell.
 public static bool Parse(string command,out string file,out string args){
 file=args=null;
 if(string.IsNullOrWhiteSpace(command))return false;
 command=Environment.ExpandEnvironmentVariables(command.Trim());
 Match m=command.StartsWith("\"")?Regex.Match(command,"\\A\"([^\"]+)\"\\s*(.*)\\z"):Regex.Match(command,@"\A(.+?\.(?:exe|com))(?:\s+(.*))?\z",RegexOptions.IgnoreCase);
 if(!m.Success)return false;
 file=m.Groups[1].Value;args=m.Groups[2].Value;
 return file.Length>0;
 }
 // True when path is strictly inside root. Used before any recursive delete.
 public static bool Inside(string root,string path){
 string r=Path.GetFullPath(root).TrimEnd('\\')+"\\",p=Path.GetFullPath(path).TrimEnd('\\')+"\\";
 return p.Length>r.Length&&p.StartsWith(r,StringComparison.OrdinalIgnoreCase);
 }
 public static bool RunningFrom(string folder){
 foreach(var process in Process.GetProcesses()){
 try{
 string file=process.MainModule.FileName;
 if(Inside(folder,file))return true;
 }catch(Exception){}
 finally{process.Dispose();}
 }
 return false;
 }
}
