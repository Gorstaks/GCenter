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
 // Matches a Windows uninstall DisplayName to a project: "Name", "Name 1.2.3", "Name version 1.2", "Name v1.2", "Name 1.2 (x64)".
 // Other products that only start with the name, such as "Name Agent", do not match.
 public static bool TitleMatches(string title,string name){
 if(string.IsNullOrWhiteSpace(title)||string.IsNullOrEmpty(name))return false;
 return Regex.IsMatch(title.Trim(),@"\A"+Regex.Escape(name)+@"(?:\s+(?:version\s+)?v?\d+(?:\.\d+)*)?(?:\s*\([^)]*\))?\z",RegexOptions.IgnoreCase);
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
