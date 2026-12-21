using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

partial class Center {
 static string historyFile{get{return Path.Combine(settingsDir,"history.log");}}
 static string appsRoot{get{return Path.Combine(settingsDir,"Apps");}}
 static readonly object logLock=new object();
 static void Log(string line){
 try{
 lock(logLock){
 Directory.CreateDirectory(settingsDir);
 var file=new FileInfo(historyFile);
 if(file.Exists&&file.Length>512*1024){
 string old=historyFile+".old";
 if(File.Exists(old))File.Delete(old);
 File.Move(historyFile,old);
 }
 File.AppendAllText(historyFile,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"  "+line.Replace("\r"," ").Replace("\n"," ")+Environment.NewLine);
 }
 }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 // Search text supports: is:update, is:installed, is:available, is:pinned, is:managed, kind:portable|setup|package|system.
 // Any other word must appear in the project name.
 static bool SearchMatch(Project p,string text){
 foreach(var token in text.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)){
 string t=token.ToLowerInvariant();
 if(t.StartsWith("is:")){
 string v=t.Substring(3);
 bool ok=v=="update"?p.Status=="Update":v=="installed"?p.Installed!=null:v=="available"?p.Status=="Available":v=="pinned"?pinned.Contains(p.Name):v=="managed"?p.Location!=null:false;
 if(!ok)return false;
 }else if(t.StartsWith("kind:")){
 string v=t.Substring(5);
 if(v.Length==0||p.Kind==null||!p.Kind.Replace(" ","").ToLowerInvariant().StartsWith(v))return false;
 }else if(p.Name.IndexOf(token,StringComparison.OrdinalIgnoreCase)<0)return false;
 }
 return true;
 }
 static void ManagedButtons(Project p){
 string version,previous=null;int old=0;
 try{
 if(p.Location!=null){
 string folder=Managed.Base(p.Name);
 previous=Managed.Previous(folder,out version)==null?null:version;
 old=Managed.OldFolders(folder).Length;
 }
 }catch(IOException){}catch(UnauthorizedAccessException){}
 Btn("Rollback").Visibility=previous==null?Visibility.Collapsed:Visibility.Visible;
 Btn("Rollback").Content="Switch to "+previous;
 Btn("Prune").Visibility=old==0?Visibility.Collapsed:Visibility.Visible;
 Btn("Prune").Content="Remove "+old+" old version"+(old==1?"":"s");
 }
 static async void Rollback(Project p){
 w.IsEnabled=false;
 try{
 string folder=Managed.Base(p.Name),version;
 string target=Managed.Previous(folder,out version);
 if(target==null){MessageBox.Show(w,"No earlier version is kept for "+p.Name+".","Switch version");return;}
 string current=Managed.Restore(folder,out p.Installed);
 if(MessageBox.Show(w,"Switch "+p.Name+" from "+p.Installed+" to "+version+"?\n\nAutomatic updates and Update All will offer the newer release again.","Switch version",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 if(await Task.Run(()=>Removal.RunningFrom(current))){MessageBox.Show(w,p.Name+" is running. Close it and try again.","Switch version");return;}
 string id=Path.GetFileName(target),from=p.Installed;
 Managed.Commit(folder,id,version);
 Log(p.Name+" switched from "+from+" to "+version);
 Scan();
 }catch(Exception e){MessageBox.Show(w,e.Message,"Switch version");}
 finally{w.IsEnabled=true;w.Activate();}
 }
 static async void Prune(Project p){
 w.IsEnabled=false;
 try{
 string folder=Managed.Base(p.Name);
 var old=Managed.OldFolders(folder);
 if(old.Length==0)return;
 long bytes=old.Sum(d=>Managed.Size(d));
 if(MessageBox.Show(w,"Delete "+old.Length+" old version(s) of "+p.Name+" ("+(bytes/1048576d).ToString("0.#")+" MB)?\n\nThe active version stays. Files saved inside old folders are lost.","Remove old versions",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 if(await Task.Run(()=>old.Any(d=>Removal.RunningFrom(d)))){MessageBox.Show(w,"An old version is running. Close it and try again.","Remove old versions");return;}
 int count=await Task.Run(()=>Managed.Prune(folder));
 Log(p.Name+" removed "+count+" old version(s)");
 Show();
 }catch(Exception e){MessageBox.Show(w,e.Message,"Remove old versions");}
 finally{w.IsEnabled=true;w.Activate();}
 }
 static string[] AppFolders(){
 return Directory.Exists(appsRoot)?Directory.GetDirectories(appsRoot):new string[0];
 }
 static string CheckInstalls(out string[] broken){
 var text=new StringBuilder();var bad=new System.Collections.Generic.List<string>();
 long total=0;int apps=0;
 foreach(var dir in AppFolders()){
 string version,current=null,name=Path.GetFileName(dir);
 try{current=Managed.Restore(dir,out version);}catch(IOException){version=null;}catch(UnauthorizedAccessException){version=null;}
 long size=Managed.Size(dir);total+=size;apps++;
 if(current==null){bad.Add(dir);text.AppendLine("BROKEN   "+name+"   no valid current version ("+(size/1048576d).ToString("0.#")+" MB)");continue;}
 int old=Managed.OldFolders(dir).Length;
 text.AppendLine("OK       "+name+"   "+version+"   "+(size/1048576d).ToString("0.#")+" MB"+(old>0?"   "+old+" old version(s)":""));
 }
 broken=bad.ToArray();
 return (apps==0?"No managed packages are installed.":apps+" managed package(s), "+(total/1048576d).ToString("0.#")+" MB in "+appsRoot+"\n\n"+text+"\n"+(bad.Count==0?"No problems found.":bad.Count+" broken folder(s). Use Remove broken to delete them."));
 }
 static void Maintenance(){
 var d=new Window{Owner=w,Title="Maintenance",Width=680,Height=470,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var panel=new DockPanel{Margin=new Thickness(16)};
 var row=new WrapPanel{Margin=new Thickness(0,10,0,0)};
 DockPanel.SetDock(row,Dock.Bottom);panel.Children.Add(row);
 var box=new TextBox{IsReadOnly=true,FontFamily=new System.Windows.Media.FontFamily("Consolas"),TextWrapping=TextWrapping.NoWrap,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(8)};
 panel.Children.Add(box);
 string[] broken=new string[0];
 Func<string,Button> add=label=>{var b=new Button{Content=label,Padding=new Thickness(12,6,12,6),Margin=new Thickness(0,0,8,6)};row.Children.Add(b);return b;};
 Action check=()=>{box.Text=CheckInstalls(out broken);};
 add("Check installs").Click+=(s,e)=>check();
 add("History").Click+=(s,e)=>{
 try{
 var lines=File.Exists(historyFile)?File.ReadAllLines(historyFile):new string[0];
 box.Text=lines.Length==0?"No installs, updates or removals recorded yet.":string.Join("\n",lines.Reverse().Take(300));
 }catch(IOException ex){box.Text=ex.Message;}
 };
 add("Remove all old versions").Click+=async (s,e)=>{
 try{
 var targets=AppFolders().SelectMany(a=>Managed.OldFolders(a)).ToArray();
 if(targets.Length==0){box.Text="No old versions to remove.";return;}
 long bytes=targets.Sum(t=>Managed.Size(t));
 if(MessageBox.Show(d,"Delete "+targets.Length+" old version folder(s), "+(bytes/1048576d).ToString("0.#")+" MB? Active versions stay.","Remove old versions",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 if(await Task.Run(()=>targets.Any(t=>Removal.RunningFrom(t)))){box.Text="An old version is running. Close it and try again.";return;}
 int removed=0;
 await Task.Run(()=>{foreach(var a in AppFolders())removed+=Managed.Prune(a);});
 Log("Maintenance removed "+removed+" old version(s)");
 box.Text="Removed "+removed+" old version folder(s).";
 }catch(Exception ex){box.Text=ex.Message;}
 };
 add("Remove broken").Click+=async (s,e)=>{
 try{
 string[] ignored;box.Text=CheckInstalls(out ignored);broken=ignored;
 if(broken.Length==0)return;
 if(MessageBox.Show(d,"Delete these folders?\n\n"+string.Join("\n",broken),"Remove broken",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 if(await Task.Run(()=>broken.Any(t=>Removal.RunningFrom(t)))){box.Text="A broken package is running. Close it and try again.";return;}
 var targets=broken;
 await Task.Run(()=>{foreach(var t in targets)if(Removal.Inside(appsRoot,t))Directory.Delete(t,true);});
 Log("Maintenance removed "+targets.Length+" broken folder(s)");
 check();
 }catch(Exception ex){box.Text=ex.Message;}
 };
 d.Closed+=(s,e)=>Scan();
 d.Content=panel;
 check();
 d.ShowDialog();
 }
 static bool RestorePoint(string name){
 var psi=new ProcessStartInfo("powershell.exe","-NoProfile -WindowStyle Hidden -Command \"try{Checkpoint-Computer -Description 'GCenter before "+name+"' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop -WarningAction Stop}catch{exit 1}\""){UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Hidden};
 try{
 using(var process=Process.Start(psi)){
 if(process==null)return false;
 process.WaitForExit();
 bool ok=process.ExitCode==0;
 Log("Restore point before "+name+": "+(ok?"created":"failed"));
 return ok;
 }
 }catch(System.ComponentModel.Win32Exception){return false;}
 }
}
