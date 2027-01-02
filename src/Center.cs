using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Markup;
using System.Reflection;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly:AssemblyProduct("GCenter")]
[assembly:AssemblyVersion("0.1.10.0")]
public class Project { public Latest CheckedRelease; public DateTime CheckedAt;
 public string Bundled,Name,Dir,Group,Release,Target,Action,Installed,Package,App,Status,Language,Date,Kind,Location,Tool,Uninstall;
 public string[] Topics;
 public string Doc {get;set;}
 public string Title {get{return Name;}}
 public string Info {get{return (Installed==null?(Status??Action??Group):"Installed "+Installed+(Status=="Update"?" · Update":""))+(Package!=null?" · GitHub "+Package:Bundled=="source"?" · Source":Bundled!=null?" · Bundled "+Bundled:" · "+Language);}}
}
partial class Center {
 static Window w;
 static T Get<T>(string n) where T:class{return (T)w.FindName(n);}
 static Button Btn(string n){return Get<Button>(n);}
 static ListBox groups,list;
 static TextBox search;
 static List<Project> all=new List<Project>();
 static string root=Environment.SystemDirectory;
 static string pins=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GCenter","pins.txt");
 static HashSet<string> pinned=new HashSet<string>();
 // Group tabs come from each repository's GitHub topics (see catalog.json), not from a
 // hardcoded membership list. The first matching keyword in this ordered table wins;
 // repos with no match land in Other. Kind (Setup/Portable/System tool/Package/Image)
 // likewise reads the installer/portable/system-tool/disk-image/package topics (Managed.Kind).
 static readonly string[][] groupTopics={
 new[]{"Deployment","deployment","provisioning","autounattend","wim","dism","debloat","oem","drivers","lgpo","group-policy","baseline","registry","inf","winget"},
 new[]{"Security","security","edr","hardening","antivirus","threat-detection","intrusion-detection","firewall"},
 new[]{"Networking","networking","vpn","pihole","adblock","proxy","pac","network"},
 new[]{"Utilities","benchmark","memory","ram","rainmeter","widgets","keyboard-layout","croatian","infinity-engine","baldurs-gate","game-mod","optimization","utilities","skins","desktop-customization","performance","diagnostics"},
 new[]{"Applications","browser","audio","messenger","football","ai","llm","local-llm","webllm","coding-assistant","package-manager","software-updater"},
 new[]{"Development","development","autohotkey","batch","c","html","scoop","scripts","tools"},
 };
 static string GroupOf(Repo r){
 if(r.topics==null)return "Other";
 foreach(var g in groupTopics)for(int i=1;i<g.Length;i++)if(r.topics.Contains(g[i]))return g[0];
 return "Other";
 }
 static Project Current {get{return list.SelectedItem as Project;}}
 static bool In(string names,string n){return names.Split(' ').Contains(n);}
 static void Filter(){
 string g=(string)groups.SelectedItem, old=Current==null?"Benchmark":Current.Name;
 var rows=all.Where(p=>(g=="All projects"||g==p.Group||(g=="Installed"&&p.Installed!=null)||(g=="Updates"&&p.Status=="Update")||(g=="Pinned"&&pinned.Contains(p.Name))||(g=="Quick actions"&&(p.Action!=null||p.App!=null)))&&SearchMatch(p,search.Text)).ToList();
 Get<TextBlock>("Empty").Text=rows.Count>0?"":g=="Updates"?"No matching GitHub updates.":g=="Installed"?"No matching installed apps or packages.":"No projects match this selection."; list.ItemsSource=rows; list.SelectedItem=rows.FirstOrDefault(p=>p.Name==old)??rows.FirstOrDefault();
 if(Current!=null)list.ScrollIntoView(Current);
 Get<TextBlock>("Count").Text=rows.Count+" of "+all.Count+"   ·   Ctrl+F to search"; Show();
 }
 static void Show(){
 var p=Current;Get<Grid>("Detail").Visibility=p==null?Visibility.Hidden:Visibility.Visible;if(p==null)return;
 Get<TextBlock>("Category").Text=p.Group.ToUpperInvariant();
 Get<TextBlock>("Heading").Text=p.Name;
 Get<TextBlock>("VersionLabel").Text=p.Language+"   /   Last push "+p.Date+(p.Kind=="Image"?"":"\n"+(p.Location!=null?"Managed: ":"Installed: ")+(p.Installed??"not detected"))+(p.Package!=null?"    /    GitHub: "+p.Package:p.Bundled!=null?"    /    Bundled tag: "+p.Bundled:"    /    Release unknown");
 Btn("Files").Visibility=p.Location==null?Visibility.Collapsed:Visibility.Visible;
 Btn("Tool").Visibility=p.Tool==null?Visibility.Collapsed:Visibility.Visible;
 Btn("InstalledApp").Visibility=p.App==null?Visibility.Collapsed:Visibility.Visible;
 Btn("RunApp").Visibility=p.Action==null?Visibility.Collapsed:Visibility.Visible;
 Btn("RunApp").Content=p.Action;
 Btn("Silent").Visibility=p.Kind=="Setup"&&(p.Action=="Install"||p.Action=="Update")?Visibility.Visible:Visibility.Collapsed;
 ManagedButtons(p);
 Btn("Remove").Visibility=CanUninstall(p)?Visibility.Visible:Visibility.Collapsed;
 Btn("Pin").Content=pinned.Contains(p.Name)?"Unpin":"Pin";
 var box=Get<TextBox>("Preview");box.Text=(string.IsNullOrWhiteSpace(p.Doc)?"Open the README on GitHub for project details.":p.Doc)+(p.Installed!=null&&p.Location==null&&p.Kind!="Setup"&&p.Kind!="Self"?"\n\nWindows installation. Use the project installer for updates.":p.Kind=="System tool"?"\n\n"+"Package updates replace the managed files. Use Run setup separately to apply system changes.\n\n":p.Kind=="Package"?"\n\nPackage installation stores the files without applying scripts or system settings.\n\n":"");box.ScrollToHome();
 }
 static void Bind(string name,Action<Project> a){Btn(name).Click+=(s,e)=>{try{if(Current!=null)a(Current);}catch(Exception ex){MessageBox.Show(w,ex.Message,"GCenter");}};}
 static void Open(string path){Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
 [STAThread] static int Main(string[] args){
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))w=(Window)XamlReader.Load(stream);
 using(var icon=Assembly.GetExecutingAssembly().GetManifestResourceStream("GCenter.ico"))w.Icon=System.Windows.Media.Imaging.BitmapFrame.Create(icon,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
 groups=Get<ListBox>("Groups");list=Get<ListBox>("Projects");search=Get<TextBox>("Search");
 Get<TextBlock>("Host").Text="github.com/Gorstaks"+"   /   "+Environment.ProcessorCount+" logical CPUs";
 try{if(File.Exists(pins))pinned.UnionWith(File.ReadAllLines(pins));}catch(IOException){}catch(UnauthorizedAccessException){}
 groups.ItemsSource=new[]{"All projects","Pinned","Quick actions","Installed","Updates"}.Concat(groupTopics.Select(g=>g[0])).Concat(new[]{"Other"}).ToArray();groups.SelectedIndex=0;
 groups.SelectionChanged+=(s,e)=>Filter();search.TextChanged+=(s,e)=>Filter();list.SelectionChanged+=(s,e)=>Show();
 w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control){search.Focus();search.SelectAll();}};
 Btn("UpdateAll").Click+=(s,e)=>UpdateAll(); Btn("Refresh").Click+=(s,e)=>Scan();
 Bind("Remove",Uninstall);Bind("Rollback",Rollback);Bind("Prune",Prune);Btn("Maint").Click+=(s,e)=>Maintenance();Bind("Silent",p=>Transfer(p,true,true));Bind("Files",p=>Open(p.Location));Bind("Tool",SetupTool);Btn("Self").Click+=(s,e)=>{search.Clear();groups.SelectedIndex=0;list.SelectedItem=all.FirstOrDefault(x=>x.Name=="GCenter");if(Current!=null)list.ScrollIntoView(Current);};
 Bind("Folder",p=>Open(p.Dir));Bind("Release",p=>Transfer(p,false));Bind("Docs",p=>Open(p.Dir+"#readme"));
 Bind("Copy",p=>Clipboard.SetText(p.Dir));
 Bind("Pin",p=>{if(!pinned.Add(p.Name))pinned.Remove(p.Name);Directory.CreateDirectory(Path.GetDirectoryName(pins));File.WriteAllLines(pins,pinned);Filter();});
 Bind("InstalledApp",p=>{if(MessageBox.Show(w,"Launch "+p.App+"?","GCenter",MessageBoxButton.YesNo)==MessageBoxResult.Yes)Open(p.App);}); Bind("RunApp",p=>Transfer(p,true));
 Monitor();var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};timer.Tick+=(s,e)=>Monitor();timer.Start(); Seed();
 if(args.Contains("--test-replacement")&&Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true"){
 string current=Assembly.GetExecutingAssembly().Location;
 string expected=Path.Combine(Environment.GetEnvironmentVariable("RUNNER_TEMP"),"GCenter-smoke","GCenter.exe");
 if(!string.Equals(expected,current,StringComparison.OrdinalIgnoreCase))return 5;
 string stage=current+".new";
 File.Copy(current,stage);
 Managed.ReplaceBuild(current,stage,file=>{
 using(var test=Process.Start(new ProcessStartInfo(file,"--test"){UseShellExecute=true})){
 if(!test.WaitForExit(30000)||test.ExitCode!=0)throw new IOException("Replacement failed.");
 }
 });
 return 0;
 }
 if(args.Contains("--test")){
 if(System.Net.ServicePointManager.SecurityProtocol!=System.Net.SecurityProtocolType.SystemDefault)return 7;
 if(!TestQueue())return 6;
 if(ReleaseVersions.Decision("1.2","1.2.0")!="Current"||ReleaseVersions.Decision("1.9","1.10")!="Update"||ReleaseVersions.Decision("2.0","1.9")!="Newer installed"||ReleaseVersions.Decision("unknown","1.1")!="Review")return 4; w.Show(); Monitor(); w.Measure(new Size(1080,720));w.Arrange(new Rect(0,0,1080,720));
 search.Text="benchmark";if(list.Items.Count!=1||Current.Name!="Benchmark")return 2;
 if(string.IsNullOrWhiteSpace(Current.Doc)||!Get<TextBox>("Preview").Text.StartsWith(Current.Doc)||Current.Bundled==null||!Get<TextBlock>("VersionLabel").Text.Contains(Current.Bundled))return 7;
 if(all.Any(p=>p.Installed!=null&&!p.Info.Contains("Installed "+p.Installed)))return 8;
 search.Text="Gnyida";
 if(Current==null||!Get<TextBox>("Preview").Text.StartsWith(Current.Doc)||Current.Doc.TrimEnd().EndsWith("entirely in"))return 9;
 search.Clear();groups.SelectedIndex=2;
 File.WriteAllLines("check.txt",new[]{Get<TextBlock>("Stats").Text}.Concat(all.Select(p=>p.Name+" "+p.Group+" "+p.Action+" "+p.Package+" "+p.Target)));
 w.Close();return list.Items.Count==all.Count(p=>p.Action!=null||p.App!=null)?0:3;}
 return RunDesktop(args);
 }
}











