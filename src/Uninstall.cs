using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;

partial class Center {
 static bool CanUninstall(Project p){
 return p.Kind!="Self"&&p.Kind!="Image"&&(p.Uninstall!=null||p.Location!=null);
 }
 static async void Uninstall(Project p){
 if(!CanUninstall(p))return;
 w.IsEnabled=false;
 try{
 if(p.Location!=null)await UninstallManaged(p);else await UninstallRegistered(p);
 }catch(Exception e){MessageBox.Show(w,e.Message,"Uninstall "+p.Name);}
 finally{w.IsEnabled=true;w.Activate();}
 }
 static async Task UninstallRegistered(Project p){
 string file,args;
 if(!Removal.Parse(p.Uninstall,out file,out args))throw new IOException("Windows has no usable uninstall command for "+p.Name+". Use Settings > Apps.");
 if(Process.GetProcessesByName(Path.GetFileNameWithoutExtension(p.App??p.Name)).Length>0){
 if(MessageBox.Show(w,p.Name+" appears to be running. Close it first, then continue?","Uninstall "+p.Name,MessageBoxButton.OKCancel,MessageBoxImage.Warning,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
 }
 if(MessageBox.Show(w,"Run the uninstaller for "+p.Name+" "+p.Installed+"?\n\n"+file+" "+args,"Uninstall "+p.Name,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 int code;
 using(var process=Process.Start(new ProcessStartInfo(file,args){UseShellExecute=true})){
 if(process==null)throw new IOException("Windows did not start the uninstaller.");
 code=await Task.Run(()=>{process.WaitForExit();return process.ExitCode;});
 }
 Log(p.Name+" uninstaller exit code "+code);
 Scan();
 if(code!=0&&code!=3010&&code!=1641)MessageBox.Show(w,"The uninstaller exited with code "+code+". It may have been cancelled.","Uninstall "+p.Name);
 }
 static async Task UninstallManaged(Project p){
 string folder=Managed.Base(p.Name),downloads=Path.Combine(settingsDir,"Downloads",p.Name);
 string root=Path.Combine(settingsDir,"Apps");
 if(!Removal.Inside(root,folder))throw new IOException("Unexpected package location.");
 string note=p.Kind=="System tool"?"\n\nThis removes only the files GCenter manages. Services, scheduled tasks, firewall rules and policies applied by Run setup stay in place. Follow the project's uninstall instructions first.":"";
 if(MessageBox.Show(w,"Delete all managed versions of "+p.Name+" and its downloads?\n\n"+folder+"\n\nFiles you saved inside this folder will be lost."+note,"Uninstall "+p.Name,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 if(await Task.Run(()=>Removal.RunningFrom(folder))){
 MessageBox.Show(w,p.Name+" is running. Close it and try again.","Uninstall "+p.Name);return;
 }
 await Task.Run(()=>{
 if(Directory.Exists(folder))Directory.Delete(folder,true);
 if(Directory.Exists(downloads)&&Removal.Inside(Path.Combine(settingsDir,"Downloads"),downloads))Directory.Delete(downloads,true);
 });
 Log(p.Name+" managed files removed");
 Scan();
 }
}
