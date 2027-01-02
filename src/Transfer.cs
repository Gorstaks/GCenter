using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Runtime.InteropServices;

[ComImport, Guid("73db1241-1e85-4581-8e4f-a81e1d0f8c57"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAttachmentExecute {
 void SetClientTitle([MarshalAs(UnmanagedType.LPWStr)]string title);
 void SetClientGuid(ref Guid guid);
 void SetLocalPath([MarshalAs(UnmanagedType.LPWStr)]string path);
 void SetFileName([MarshalAs(UnmanagedType.LPWStr)]string name);
 void SetSource([MarshalAs(UnmanagedType.LPWStr)]string url);
 void SetReferrer([MarshalAs(UnmanagedType.LPWStr)]string url);
 void CheckPolicy();
 void Prompt(IntPtr parent,int prompt,out int action);
 void Save();
}
partial class Center {
 // Attachment Services is apartment-threaded and IAttachmentExecute has no proxy, so it only
 // works on an STA thread. ZIP extraction runs on the thread pool (MTA); hop to an STA there.
 static void Mark(string path,Asset asset){
 if(Thread.CurrentThread.GetApartmentState()==ApartmentState.STA){MarkSta(path,asset);return;}
 Exception error=null;
 var t=new Thread(()=>{try{MarkSta(path,asset);}catch(Exception e){error=e;}}){IsBackground=true};
 t.SetApartmentState(ApartmentState.STA);t.Start();t.Join();
 if(error!=null)throw new IOException("Could not mark "+Path.GetFileName(path)+" as downloaded: "+error.Message,error);
 }
 static void MarkSta(string path,Asset asset){
 try{
 var checker=(IAttachmentExecute)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("4125dd96-e03a-4103-8f70-e0597d803b9c")));
 try{checker.SetLocalPath(path);checker.SetSource(asset.browser_download_url);checker.Save();}
 finally{Marshal.FinalReleaseComObject(checker);}
 }catch{if(File.Exists(path))File.Delete(path);throw;}
 }
 static void CheckAttachment(string path,Asset asset){Mark(path,asset);Packages.Verify(path,asset);}
 static Asset Choose(Window parent,Latest release,string name){
 var files=release.assets.Where(a=>a.Valid(name)).ToArray();
 if(files.Length==0)throw new IOException("No supported assets with GitHub SHA-256 checksums in this release.");
 var dialog=new Window{Owner=parent,Title=name+" "+release.tag_name,Width=540,Height=340,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var panel=new DockPanel{Margin=new Thickness(15)};
 var ok=new Button{Content="Download selected file",Padding=new Thickness(10),IsDefault=true};
 DockPanel.SetDock(ok,Dock.Bottom);panel.Children.Add(ok);
 var items=new ListBox{ItemsSource=files,SelectedIndex=0};panel.Children.Add(items);
 ok.Click+=(s,e)=>dialog.DialogResult=true;dialog.Content=panel;
 return dialog.ShowDialog()==true?(Asset)items.SelectedItem:null;
 }
 static bool restartingApp;
 static async void Transfer(Project p,bool setup,bool silent=false){
 w.IsEnabled=false;
 try{await TransferOne(p,setup,"",null,false,default(CancellationToken),silent);}
 catch(Exception e){MessageBox.Show(w,e.Message,"GCenter");}
 finally{if(!restartingApp){w.IsEnabled=true;w.Activate();}}
 }
 static async Task<string> TransferOne(Project p,bool setup,string prefix,Latest checkedRelease,bool unattended=false,CancellationToken outer=default(CancellationToken),bool silent=false){
 string result;
 try{result=await TransferCore(p,setup,prefix,checkedRelease,unattended,outer,silent);}
 catch(Exception e){Log(p.Name+" "+(setup?"install/update":"download")+" failed: "+e.Message);throw;}
 Log(p.Name+" "+(setup?(unattended?"automatic update":silent?"silent install/update":"install/update"):"download")+": "+result);
 return result;
 }
 static async Task<string> TransferCore(Project p,bool setup,string prefix,Latest checkedRelease,bool unattended,CancellationToken outer,bool silent){
 bool batch=checkedRelease!=null;
 var cancel=CancellationTokenSource.CreateLinkedTokenSource(outer);
 var status=new TextBlock{Text="Checking GitHub release…",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12)};
 var bar=new ProgressBar{Height=12,Margin=new Thickness(12),IsIndeterminate=true};
 var stop=new Button{Content=batch?"Cancel remaining updates":"Cancel",Margin=new Thickness(12)};
 var panel=new StackPanel();panel.Children.Add(status);panel.Children.Add(bar);panel.Children.Add(stop);
 var dialog=unattended?null:new Window{Owner=w,Title=prefix+p.Name,Content=panel,Width=470,Height=205,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 bool active=true;
 if(!unattended)dialog.Closing+=(s,e)=>{if(active){if(stop.IsEnabled)cancel.Cancel();e.Cancel=true;}};
 stop.Click+=(s,e)=>cancel.Cancel();
 if(!unattended)dialog.Show();
 try{
 var latest=checkedRelease??await Task.Run(()=>Check(p));
 cancel.Token.ThrowIfCancellationRequested();
 if(unattended&&(!AutoEligible(p)||!automatic))return "Skipped";
 var asset=setup?Managed.Pick(p.Name,latest):Choose(dialog,latest,p.Name);
 if(asset==null){if(setup)throw new IOException("No supported package with a GitHub checksum.");return "Skipped";}
 if(setup&&p.Package!=null&&latest.tag_name.TrimStart('v','V')!=p.Package)throw new IOException("Release changed. Refresh and try again.");
 if(setup){
 ApplyRelease(p,latest);Filter();
 if(p.Action==null){if(!batch)MessageBox.Show(dialog,"Release status: "+p.Status);return p.Status;}
 }
 if(unattended&&p.Kind=="Setup"&&p.App!=null){
 var running=Process.GetProcessesByName(Path.GetFileNameWithoutExtension(p.App));
 foreach(var item in running)item.Dispose();
 if(running.Length!=0)return "Deferred while running";
 }
 string fingerprint=Path.Combine(settingsDir,"GTalk.checked");
 if(unattended&&p.Name=="GTalk"&&File.Exists(fingerprint)&&File.ReadAllText(fingerprint)==asset.digest+" "+p.Installed)return "Current";
 string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GCenter","Downloads",p.Name,Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(folder);
 string path=Path.Combine(folder,asset.name);
 status.Text="Downloading "+asset;bar.IsIndeterminate=false;
 await Task.Run(()=>Packages.Download(p.Name,asset,path,n=>bar.Dispatcher.BeginInvoke(new Action(()=>{bar.Value=n;if(n==100)status.Text="Checking SHA-256…";})),cancel.Token));
 stop.IsEnabled=false;
 CheckAttachment(path,asset);
 cancel.Token.ThrowIfCancellationRequested();
 if(!setup){Open(folder);return "Downloaded";}
 if(p.Kind=="Self"){restartingApp=UpdateSelf(p,asset,path,dialog,unattended);return restartingApp?"Restarting":"Skipped";}
 if(p.Kind!="Setup"){
 stop.IsEnabled=true;
 await InstallPackage(p,latest,asset,path,status,cancel.Token,batch);
 return p.Tool==null?"Updated":"Package updated; run setup separately";
 }
 string version=FileVersionInfo.GetVersionInfo(path).ProductVersion;
 var decision=ReleaseVersions.Decision(p.Installed,version);
 if(unattended&&p.Name=="GTalk"&&(decision=="Current"||decision=="Newer installed"))File.WriteAllText(fingerprint,asset.digest+" "+p.Installed);
 if(decision!="Update"&&decision!="Install"){if(!batch)MessageBox.Show(dialog,"Installer version: "+version+"\n"+decision+". Setup was not started.");return decision;}
 if(unattended&&decision!="Update")return "Skipped";
 if(!unattended&&MessageBox.Show(dialog,decision+" "+p.Name+" "+version+"?\n\n"+asset.name+"\nSHA-256 matches GitHub. Continue only if you trust this publisher.","GCenter",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return "Skipped";
 status.Text="Waiting for setup to finish…";
 Packages.Verify(path,asset);
 cancel.Token.ThrowIfCancellationRequested();
 var start=new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=folder};
 if(unattended){
 var actual=new Project{Name=p.Name};Detect(actual);
 if(actual.Installed==null||ReleaseVersions.Decision(actual.Installed,version)!="Update")return "Skipped: installation changed";
 }
 if(unattended||silent){
 var command=await Task.Run(()=>Managed.Silent(path,p.Name,Path.Combine(settingsDir,"silent-args.txt")));
 if(command==null){
 if(unattended)return "Skipped: unknown installer type";
 throw new IOException("GCenter cannot tell how to install "+p.Name+" silently. Use Install, or add a line "+p.Name+"=arguments to "+Path.Combine(settingsDir,"silent-args.txt")+".");
 }
 start.FileName=command.File;start.Arguments=command.Args;
 }
 using(var process=Process.Start(start)){
 if(process==null)throw new IOException("Windows did not start setup.");
 await Task.Run(()=>process.WaitForExit());
 if(process.ExitCode!=0&&process.ExitCode!=3010&&process.ExitCode!=1641)throw new IOException("Installer exit code "+process.ExitCode);
 }
 if(!batch){Scan();return "Setup finished";}
 p.Installed=p.App=null;Detect(p);ApplyRelease(p,latest);
 var installed=ReleaseVersions.Number(p.Installed);
 return installed!=null&&ReleaseVersions.Number(version)!=null&&installed>=ReleaseVersions.Number(version)?"Updated":"Setup finished; version unconfirmed";
 }catch(Exception){if(cancel.IsCancellationRequested)return "Cancelled";throw;}
 finally{active=false;if(!unattended)dialog.Close();cancel.Dispose();if(restartingApp)Application.Current.Shutdown();}
 }
}


