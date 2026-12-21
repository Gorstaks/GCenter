using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

partial class Center {
 static Forms.NotifyIcon tray;
 static Forms.ToolStripMenuItem automaticItem;
 static DispatcherTimer schedule;
 static bool automatic,backgroundBusy,quitting;
 static CancellationTokenSource backgroundCancel;
 static readonly string settingsDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GCenter");
 static readonly string enabledFile=Path.Combine(settingsDir,"automatic.enabled");
 static readonly string reportFile=Path.Combine(settingsDir,"last-check.txt");
 static void Notify(string message){
 if(tray!=null&&tray.Visible)tray.ShowBalloonTip(5000,"GCenter",message,Forms.ToolTipIcon.Info);
 }
 static void RestoreWindow(){
 if(!w.IsVisible)w.Show();
 w.WindowState=WindowState.Normal;w.Activate();
 }
 static void DisplaySetting(){
 automaticItem.Checked=automatic;
 Btn("Auto").Content=automatic?"Auto updates: On":"Auto updates: Off";
 }
 static void ToggleAutomatic(){
 if(!automatic&&MessageBox.Show(w,"Check GitHub at startup and every six hours? GCenter will download and run updates from Gorstaks, including unsigned installers and GCenter itself. Windows may ask for permission. System tool setup stays manual.","Enable automatic updates",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 try{
 Directory.CreateDirectory(settingsDir);
 if(automatic)File.Delete(enabledFile);else File.WriteAllText(enabledFile,"enabled");
 automatic=!automatic;DisplaySetting();
 if(!automatic){if(backgroundCancel!=null)backgroundCancel.Cancel();Notify("Automatic updates paused. Active installers can finish.");}
 else{Notify("Automatic updates enabled.");ScheduleNext(TimeSpan.FromSeconds(2));}
 }catch(Exception e){MessageBox.Show(e.Message,"GCenter");}
 }
 static void ScheduleNext(TimeSpan delay){
 schedule.Stop();schedule.Interval=delay;schedule.Start();
 }
 static void HideWindow(){
 w.Hide();
 if(!hintShown){Notify("Still running. Right-click the tray icon for updates or Exit.");hintShown=true;}
 }
 static bool hintShown,exitWhenIdle;
 static string StartupLink(){
 return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"GCenter.lnk");
 }
 static bool ConfigureShortcut(string path,bool? enable){
 string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
 if(!File.Exists(path)&&enable!=true)return false;
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
 dynamic link=shell.CreateShortcut(path);
 try{
 bool ours=string.Equals((string)link.TargetPath,exe,StringComparison.OrdinalIgnoreCase)&&link.Arguments=="--tray";
 if(!enable.HasValue)return ours;
 if(File.Exists(path)&&!ours)throw new IOException("A different GCenter shortcut already exists in your Startup folder.");
 if(!enable.Value){if(ours)File.Delete(path);return false;}
 link.TargetPath=exe;
 link.Arguments="--tray";
 link.WorkingDirectory=Path.GetDirectoryName(exe);
 link.IconLocation=exe+",0";
 link.Description="Start GCenter in the system tray";
 link.Save();
 return true;
 }finally{
 System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);
 System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
 }
 }
 static void InitTray(Application app){
 automatic=File.Exists(enabledFile);
 var menu=new Forms.ContextMenuStrip();
 menu.Items.Add("Open GCenter",null,(s,e)=>RestoreWindow());
 menu.Items.Add("Check for updates now",null,(s,e)=>{if(!automatic)RestoreWindow();BackgroundCheck();});
 var startup=new Forms.ToolStripMenuItem("Start with Windows");
 Action refreshStartup=()=>{
 try{startup.Checked=ConfigureShortcut(StartupLink(),null);startup.Enabled=true;}
 catch(Exception e){startup.Enabled=false;startup.ToolTipText=e.Message;}
 };
 refreshStartup();
 menu.Opening+=(s,e)=>refreshStartup();
 startup.Click+=(s,e)=>{
 try{startup.Checked=ConfigureShortcut(StartupLink(),!startup.Checked);}
 catch(Exception error){MessageBox.Show(error.Message,"Start with Windows");}
 };
 menu.Items.Add(startup);
 automaticItem=new Forms.ToolStripMenuItem("Automatic updates");
 automaticItem.Click+=(s,e)=>{if(!automatic)RestoreWindow();ToggleAutomatic();};menu.Items.Add(automaticItem);
 menu.Items.Add("Last automatic check",null,(s,e)=>{
 RestoreWindow();
 try{Report("Last automatic check",File.Exists(reportFile)?File.ReadAllText(reportFile):"No automatic check recorded yet.",false);}
 catch(Exception error){MessageBox.Show(error.Message,"GCenter");}
 });
 menu.Items.Add(new Forms.ToolStripSeparator());
 menu.Items.Add("Exit",null,(s,e)=>{
 if(backgroundBusy){exitWhenIdle=true;backgroundCancel.Cancel();Notify("Exiting when the current operation finishes.");return;}
 if(!w.IsEnabled){Notify("Finish or cancel the current operation first.");return;}
 quitting=true;app.Shutdown();
 });
 var size=Forms.SystemInformation.SmallIconSize;
 System.Drawing.Icon hedgehog;
 using(var source=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("GCenter.ico"))
 hedgehog=new System.Drawing.Icon(source,size);
 tray=new Forms.NotifyIcon{Icon=hedgehog,Text="GCenter",ContextMenuStrip=menu,Visible=true};
 tray.DoubleClick+=(s,e)=>RestoreWindow();
 tray.BalloonTipClicked+=(s,e)=>RestoreWindow();
 Btn("Auto").Click+=(s,e)=>ToggleAutomatic();DisplaySetting();
 schedule=new DispatcherTimer();schedule.Tick+=(s,e)=>{schedule.Stop();if(automatic)BackgroundCheck();};
 w.Closing+=(s,e)=>{if(!quitting&&!restartingApp&&!app.Dispatcher.HasShutdownStarted){e.Cancel=true;if(w.IsEnabled)HideWindow();}};
 w.StateChanged+=(s,e)=>{if(w.WindowState==WindowState.Minimized&&w.IsEnabled)HideWindow();};
 app.SessionEnding+=(s,e)=>quitting=true;
 app.Exit+=(s,e)=>{schedule.Stop();tray.Visible=false;tray.Dispose();hedgehog.Dispose();menu.Dispose();};
 }
 static bool AutoEligible(Project p){
 return p.Installed!=null&&ReleaseVersions.Number(p.Installed)!=null&&p.CheckedRelease!=null&&
 (p.Status=="Update"||p.Name=="GTalk"&&p.Action=="Check installer");
 }
 static void SaveReport(List<string> lines){
 Directory.CreateDirectory(settingsDir);
 File.WriteAllLines(reportFile,new[]{DateTime.Now.ToString("g")}.Concat(lines));
 }
 static async void BackgroundCheck(){
 if(quitting||restartingApp)return;
 if(backgroundBusy||!w.IsEnabled||!Btn("Refresh").IsEnabled||w.OwnedWindows.Count>0){
 if(automatic)ScheduleNext(TimeSpan.FromMinutes(2));return;
 }
 if(!automatic){Scan();return;}
 backgroundBusy=true; backgroundCancel=new CancellationTokenSource();
 var token=backgroundCancel.Token;
 var log=new List<string>();
 var enabled=new[]{"UpdateAll","Refresh","RunApp","InstalledApp","Tool","Release"};
 try{
 tray.Text="GCenter · Checking GitHub";
 foreach(var name in enabled)Btn(name).IsEnabled=false;
 if(!await RefreshCatalog())throw new IOException("GitHub catalog unavailable. Retrying later.");
 token.ThrowIfCancellationRequested();
 foreach(var p in all.Where(x=>x.Installed!=null&&x.Status=="Release unknown"))log.Add(p.Name+" — Check failed");
 var pending=Plan(all).Where(AutoEligible).ToList();
 if(pending.Count==0&&log.Count==0)log.Add("No updates available.");
 await RunQueue(pending,async (p,index)=>{
 if(token.IsCancellationRequested)return "Cancelled";
 tray.Text="GCenter · Updating "+(index+1)+" of "+pending.Count;
 if(p.Kind=="Self"){log.Add("Starting GCenter update to "+p.Package);SaveReport(log);}
 return await TransferOne(p,true,"",p.CheckedRelease,true,token);
 },log);
 if(!restartingApp&&log.Any(v=>v!="No updates available."&&!v.EndsWith(" — Current")))Notify("Update check complete. See Last automatic check for results.");
 }catch(OperationCanceledException){log.Add("Cancelled");}
 catch(Exception e){log.Add("Check failed: "+e.Message);Notify("Update check failed. See Last automatic check.");}
 finally{
 if(!restartingApp&&!quitting){
 try{SaveReport(log);}catch(Exception){Notify("Could not save update results.");}
 foreach(var name in enabled)Btn(name).IsEnabled=true;
 tray.Text="GCenter";Filter();
 Get<System.Windows.Controls.TextBlock>("Stats").Text=all.Count+" projects   /   "+all.Count(p=>p.Status=="Update")+" updates";
 if(automatic)ScheduleNext(TimeSpan.FromHours(6));
 }
 backgroundCancel.Dispose();backgroundCancel=null;backgroundBusy=false;
 if(exitWhenIdle&&!restartingApp){quitting=true;Application.Current.Shutdown();}
 }
 }
}


partial class Center {
 static int RunDesktop(string[] args){
 bool test=args.Contains("--test-tray"),hidden=args.Contains("--tray");
 string key=@"Local\Gorstaks.GCenter."+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value+(test?".test":"");
 using(var mutex=new Mutex(false,key))
 using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,key+".Show")){
 bool locked=false;
 try{
 try{locked=mutex.WaitOne(args.Contains("--after-update")?20000:0);}catch(AbandonedMutexException){locked=true;}
 if(!locked){if(!hidden)show.Set();return 0;}
 var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown,MainWindow=w};
 var listener=ThreadPool.RegisterWaitForSingleObject(show,(state,timedOut)=>w.Dispatcher.BeginInvoke(new Action(RestoreWindow)),null,Timeout.Infinite,false);
 app.Startup+=(sender,eventArgs)=>{
 InitTray(app);
 if(test){
 hintShown=true;
 if(w.IsVisible||!tray.Visible){quitting=true;app.Shutdown(10);return;}
 RestoreWindow();w.Close();
 bool ok=!w.IsVisible&&tray.Visible&&tray.Icon!=null&&w.Icon!=null;
 string testLink=Path.Combine(Path.GetTempPath(),"GCenter-test-"+Guid.NewGuid().ToString("N")+".lnk");
 ok=ok&&ConfigureShortcut(testLink,true)&&ConfigureShortcut(testLink,null)&&!ConfigureShortcut(testLink,false)&&!File.Exists(testLink);
 RestoreWindow();ok=ok&&w.IsVisible;
 var probe=new Project{Name="GCenter",Kind="Self",Installed="0.6.0",Status="Update",CheckedRelease=new Latest()};
 ok=ok&&AutoEligible(probe);
 probe.Installed=null;ok=ok&&!AutoEligible(probe);
 probe.Installed="0.7.0";probe.Status="Current";ok=ok&&!AutoEligible(probe);
 quitting=true;app.Shutdown(ok?0:9);return;
 }
 if(!hidden)w.Show();
 if(automatic&&!args.Contains("--after-update"))BackgroundCheck();
 else if(automatic)ScheduleNext(TimeSpan.FromHours(6));
 else Scan();
 };
 try{return app.Run();}finally{listener.Unregister(null);}
 }finally{if(locked)mutex.ReleaseMutex();}
 }
 }
}


