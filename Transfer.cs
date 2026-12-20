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
 static void Mark(string path,Asset asset){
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
 static async void Transfer(Project p,bool setup){
 var cancel=new CancellationTokenSource();
 var status=new TextBlock{Text="Checking GitHub release…",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12)};
 var bar=new ProgressBar{Height=12,Margin=new Thickness(12),IsIndeterminate=true};
 var stop=new Button{Content="Cancel",Margin=new Thickness(12)};
 var panel=new StackPanel();panel.Children.Add(status);panel.Children.Add(bar);panel.Children.Add(stop);
 var dialog=new Window{Owner=w,Title=p.Name,Content=panel,Width=470,Height=205,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 bool active=true,restarting=false;
 dialog.Closing+=(s,e)=>{if(active){cancel.Cancel();e.Cancel=true;}};
 stop.Click+=(s,e)=>cancel.Cancel();
 w.IsEnabled=false;dialog.Show();
 try{
 var latest=await Task.Run(()=>Fetch<Latest>("repos/Gorstaks/"+p.Name+"/releases/latest"));
 cancel.Token.ThrowIfCancellationRequested();
 var asset=setup?Managed.Pick(p.Name,latest):Choose(dialog,latest,p.Name);
 if(asset==null){if(setup)throw new IOException("No supported package with a GitHub checksum.");return;}
 if(setup&&p.Package!=null&&latest.tag_name.TrimStart('v','V')!=p.Package)throw new IOException("Release changed. Refresh and try again.");
 if(setup){
 ApplyRelease(p,latest);Filter();
 if(p.Action==null){MessageBox.Show(dialog,"Release status: "+p.Status);return;}
 }
 string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GCenter","Downloads",p.Name,Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(folder);
 string path=Path.Combine(folder,asset.name);
 status.Text="Downloading "+asset;bar.IsIndeterminate=false;
 await Task.Run(()=>Packages.Download(p.Name,asset,path,n=>bar.Dispatcher.BeginInvoke(new Action(()=>{bar.Value=n;if(n==100)status.Text="Checking SHA-256…";})),cancel.Token));
 stop.IsEnabled=false;
 CheckAttachment(path,asset);
 if(!setup){Open(folder);return;}
 if(p.Kind=="Self"){restarting=UpdateSelf(p,asset,path,dialog);return;}
 if(p.Kind!="Setup"){
 stop.IsEnabled=true;
 await InstallPackage(p,latest,asset,path,status,cancel.Token);
 return;
 }
 string version=FileVersionInfo.GetVersionInfo(path).ProductVersion;
 var decision=ReleaseVersions.Decision(p.Installed,version);
 if(decision!="Update"&&decision!="Install"){MessageBox.Show(dialog,"Installer version: "+version+"\n"+decision+". Setup was not started.");return;}
 if(MessageBox.Show(dialog,decision+" "+p.Name+" "+version+"?\n\n"+asset.name+"\nSHA-256 matches GitHub. Continue only if you trust this publisher.","GCenter",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 status.Text="Waiting for setup to finish…";
 Packages.Verify(path,asset);
 using(var process=Process.Start(new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=folder})){
 if(process!=null)await Task.Run(()=>process.WaitForExit());
 }
 Scan();
 }catch(Exception e){if(!cancel.IsCancellationRequested)MessageBox.Show(dialog,e.Message,"GCenter");}
 finally{active=false;w.IsEnabled=true;dialog.Close();w.Activate();cancel.Dispose();if(restarting)Application.Current.Shutdown();}
 }
}

