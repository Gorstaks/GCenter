using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

partial class Center {
 static void LocalVersion(Project p){
 p.Kind=Managed.Kind(p.Name,p.Topics);
 if(p.Kind=="Setup"){Detect(p);return;}
 if(p.Kind=="Image")return;
 p.Status="Release unknown";
 if(p.Kind=="Self"){p.Installed=Assembly.GetExecutingAssembly().GetName().Version.ToString(3);return;}
 try{
 p.Location=Managed.Restore(Managed.Base(p.Name),out p.Installed);
 if(p.Location!=null){
 var exe=Path.Combine(p.Location,p.Name+".exe");
 if(p.Kind=="Portable"&&File.Exists(exe))p.App=exe;
 if(p.Kind=="System tool"&&File.Exists(exe))p.Tool=exe;
 if(p.Name=="Hrvatski"&&File.Exists(Path.Combine(p.Location,"setup.exe")))p.Tool=Path.Combine(p.Location,"setup.exe");
 }
 }catch(IOException){}catch(UnauthorizedAccessException){}
 if(p.Location==null&&(p.Kind=="System tool"||p.Kind=="Portable"||p.Name=="TrimKit"))Detect(p);
 }
 static void ApplyRelease(Project p,Latest latest){
 p.Package=latest.tag_name.TrimStart('v','V');
 p.Action=null;
 // A Windows installation cannot be upgraded by replacing a managed ZIP or portable file.
 if(p.Installed!=null&&p.Location==null&&p.Kind!="Setup"&&p.Kind!="Self"){p.Status="Manual";return;}
 if(ReleaseVersions.Number(p.Package)==null||Managed.Pick(p.Name,latest)==null){p.Status="Manual";return;}
 p.Status=ReleaseVersions.Decision(p.Installed,p.Package);
 if(p.Status=="Update"||p.Status=="Install"){
 p.Action=p.Kind=="Self"?"Update GCenter":p.Status+(p.Kind=="System tool"||p.Kind=="Package"?" package":"");
 }else if(p.Name=="GTalk")p.Action="Check installer";
 }
 static async void SetupTool(Project p){
 try{await SetupToolCore(p);}catch(Exception e){MessageBox.Show(w,e.Message,"GCenter");}
 }
 static async Task SetupToolCore(Project p){
 string warning;
 switch(p.Name){
 case "Sentinel":warning="Installs system services and modules that can block scripts and change sign-in settings.";break;
 case "SentinelTwo":warning="Can install a scheduled monitor and apply system protection rules.";break;
 case "ScriptKiddieShield":warning="Blocks scripts machine-wide. Scripts you depend on may stop working.";break;
 case "Guardian":warning="Can change firewall rules, registry permissions and network configuration.";break;
 case "NanoAV":warning="Installs a Windows service that can block processes and quarantine files.";break;
 case "PasswordRotator":warning="Can change your account password, sign-in settings and password policy. Make sure another administrator can restore access.";break;
 case "Hrvatski":warning="Starts the keyboard layout installer.";break;
 default:return;
 }
 if(MessageBox.Show(w,warning+"\n\nRun "+p.Tool+"?","Set up "+p.Name,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 if(p.Name!="Hrvatski"){
 var choice=MessageBox.Show(w,"Create a System Restore point first? Windows asks for administrator approval. It can only create one every 24 hours by default.","Set up "+p.Name,MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Yes);
 if(choice==MessageBoxResult.Cancel)return;
 if(choice==MessageBoxResult.Yes){
 w.IsEnabled=false;
 bool ok;
 try{ok=await Task.Run(()=>RestorePoint(p.Name));}finally{w.IsEnabled=true;w.Activate();}
 if(!ok&&MessageBox.Show(w,"A restore point could not be created. System Restore may be off, a point may already exist from the last 24 hours, or approval was declined.\n\nContinue with setup anyway?","Set up "+p.Name,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 }
 }
 Log(p.Name+" setup started");
 Open(p.Tool);
 }
 static async Task InstallPackage(Project p,Latest latest,Asset asset,string path,TextBlock status,CancellationToken cancel,bool batch){
 string id=Guid.NewGuid().ToString("N"),rootDir=Managed.Base(p.Name);
 string folder=Path.Combine(rootDir,id);
 Directory.CreateDirectory(folder);
 status.Text="Installing "+p.Name+" "+p.Package+"…";
 if(asset.name.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)){
 await Task.Run(()=>Managed.Extract(path,folder,file=>{
 cancel.ThrowIfCancellationRequested();
 Mark(file,asset);
 }));
 // Source archives wrap everything in <repo>-<commit>/; install the contents directly.
 if(asset.commit!=null)Managed.Unwrap(folder);
 }else{
 var main=Path.Combine(folder,asset.name);
 File.Move(path,main);
 Packages.Verify(main,asset);
 if(p.Name=="DriversGet"){
 var config=latest.assets.FirstOrDefault(a=>a.name=="DriversGet.exe.config"&&a.Valid(p.Name));
 if(config==null)throw new IOException("Missing DriversGet configuration file.");
 var configPath=Path.Combine(folder,config.name);
 await Task.Run(()=>Packages.Download(p.Name,config,configPath,null,cancel));
 CheckAttachment(configPath,config);
 }
 }
 cancel.ThrowIfCancellationRequested();
 Managed.Commit(rootDir,id,p.Package);
 p.Installed=p.Package;p.App=null;p.Tool=null;LocalVersion(p);ApplyRelease(p,latest);Filter();
 if(batch)return; if(p.Tool!=null)MessageBox.Show(Window.GetWindow(status),"Package ready. Select Run setup to apply it to Windows. Updating this package alone does not change installed services or system settings.",p.Name);
 else if(p.App==null)Open(folder);
 }
 static bool UpdateSelf(Project p,Asset asset,string path,Window owner,bool unattended){
 var running=Assembly.GetExecutingAssembly();
 string current=running.Location;
 var next=AssemblyName.GetAssemblyName(path);
 if(next.Name!=running.GetName().Name||next.Version<=running.GetName().Version||next.Version!=ReleaseVersions.Number(p.Package))
 throw new InvalidDataException("This release is not a newer matching GCenter build.");
 if(!unattended&&MessageBox.Show(owner,"Replace "+current+" with GCenter "+p.Package+" and restart? The previous build will be kept as a .bak file.","Update GCenter",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return false;
 string stage=Path.Combine(Path.GetDirectoryName(current),"GCenter-"+Guid.NewGuid().ToString("N")+".exe");
 try{
 File.Copy(path,stage);
 Mark(stage,asset);
 Managed.Retry(()=>Packages.Verify(stage,asset));
 Managed.ReplaceBuild(current,stage,file=>{
 Managed.Retry(()=>Packages.Verify(file,asset));
 ProcessStartInfo start=new ProcessStartInfo(file){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(file),Arguments=w.IsVisible?"--after-update":"--after-update --tray"};
 Process process=null;
 Managed.Retry(()=>{process=Process.Start(start);});
 using(process){
 if(process==null)throw new IOException("Windows did not start GCenter.");
 }
 });
 }catch{
 // Leave no staged copy beside the executable after a failed update.
 try{Managed.Retry(()=>{if(File.Exists(stage))File.Delete(stage);});}catch(IOException){}catch(UnauthorizedAccessException){}
 throw;
 }
 return true;
 }
}



