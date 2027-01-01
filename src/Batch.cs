using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

partial class Center {
 static List<Project> Plan(IEnumerable<Project> projects){
 return projects.Where(p=>p.Installed!=null && (p.Status=="Update" ||
 (p.Name=="GTalk" && p.Action=="Check installer" && ReleaseVersions.Number(p.Installed)!=null)))
 .OrderBy(p=>p.Kind=="Self").ThenBy(p=>p.Name).ToList();
 }
 static bool Report(string title,string text,bool confirm){
 var d=new Window{Owner=w,Title=title,Width=540,Height=390,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var panel=new DockPanel{Margin=new Thickness(18)};
 var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
 DockPanel.SetDock(buttons,Dock.Bottom);panel.Children.Add(buttons);
 if(confirm)buttons.Children.Add(new Button{Content="Cancel",IsCancel=true,Padding=new Thickness(16,7,16,7),Margin=new Thickness(8,10,0,0)});
 var ok=new Button{Content=confirm?"Start updates":"Close",Padding=new Thickness(16,7,16,7),Margin=new Thickness(8,10,0,0)};
 ok.Click+=(s,e)=>d.DialogResult=true;buttons.Children.Add(ok);
 panel.Children.Add(new TextBox{Text=text,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(10)});
 d.Content=panel;return d.ShowDialog()==true;
 }
 static async Task RunQueue(List<Project> queue,Func<Project,int,Task<string>> run,List<string> results){
 for(int i=0;i<queue.Count;i++){
 var p=queue[i];string result;
 try{result=await run(p,i);}catch(Exception e){result="Failed: "+e.Message;}
 results.Add(p.Name+" — "+result);
 if(result=="Cancelled"){
 foreach(var rest in queue.Skip(i+1))results.Add(rest.Name+" — Not started");
 break;
 }
 }
 }
 static async void UpdateAll(){
 var results=new List<string>();
 var button=Btn("UpdateAll");
 w.IsEnabled=false;
 try{
 button.Content="Checking…";
 var candidates=all.Where(p=>p.Kind!="Image").ToArray();
 foreach(var p in candidates){
 p.Installed=p.App=p.Tool=p.Location=p.Package=p.Uninstall=null;
 LocalVersion(p);
 if(!Offered(p)){p.Status="No release";p.Action=null;continue;}
 if(p.Installed==null){
 if(p.Status=="Release unknown"&&p.Action!="Check release"){
 p.Status="Available";p.Action=p.Kind=="System tool"||p.Kind=="Package"?"Install package":"Install";
 }
 continue;
 }
 try{
 Get<TextBlock>("Stats").Text="Checking "+p.Name+"…";
 var latest=p.CheckedRelease;
 if(latest==null||DateTime.UtcNow-p.CheckedAt>TimeSpan.FromMinutes(5)){
 latest=await Task.Run(()=>Check(p));
 p.CheckedAt=DateTime.UtcNow;
 }
 p.CheckedRelease=latest;ApplyRelease(p,latest);
 if(p.Status=="Review"||p.Status=="Manual")results.Add(p.Name+" — Manual review required");
 }catch(Exception e){
 p.Action="Retry check";p.Status="Release unknown";
 results.Add(p.Name+" — Check failed: "+e.Message);
 }
 }
 Filter();
 var queue=Plan(candidates);
 if(queue.Count==0){
 Report("Update All",(results.Count==0?"All detected apps and packages are current.":"No verified updates available.\n\n"+string.Join("\n",results)),false);return;
 }
 var preview=queue.Select(p=>p.Name+"   "+p.Installed+(p.Action=="Check installer"?" → check installer version":" → "+p.Package));
 if(!Report("Update All · "+queue.Count+" items",string.Join("\n",preview)+"\n\nInstallers may ask for confirmation. System tools update their package files only. Cancel stops the remaining queue. GCenter restarts last if you approve its update.\n\n"+string.Join("\n",results),true))return;
 await RunQueue(queue,async (p,i)=>{
 button.Content=(i+1)+" / "+queue.Count;
 if(p.Kind=="Self"&&results.Count>0)Report("Results before GCenter restart",string.Join("\n",results),false);
 return await TransferOne(p,true,"Update All "+(i+1)+" / "+queue.Count+"  ·  ",p.CheckedRelease);
 },results);
 if(!restartingApp)Report("Update All results",string.Join("\n",results),false);
 }catch(Exception e){MessageBox.Show(w,e.Message,"Update All");}
 finally{
 if(!restartingApp){
 w.IsEnabled=true;button.Content="Update All";w.Activate();Filter();
 Get<TextBlock>("Stats").Text=all.Count+" projects   /   GitHub   /   "+all.Count(p=>p.Status=="Update")+" updates";
 }
 }
 }
 static bool TestQueue(){
 var queue=Plan(new[]{
 new Project{Name="GCenter",Kind="Self",Installed="1.0",Status="Update"},
 new Project{Name="Missing",Status="Update"},
 new Project{Name="Unknown",Installed="1",Status="Release unknown"},
 new Project{Name="Same",Installed="1.0",Status="Current"},
 new Project{Name="GTalk",Installed="1.0",Action="Check installer"},
 new Project{Name="Benchmark",Installed="1.0",Status="Update"}});
 if(string.Join(",",queue.Select(p=>p.Name))!="Benchmark,GTalk,GCenter")return false;
 var log=new List<string>();
 RunQueue(queue,(p,i)=>{if(i==0)throw new Exception("test");return Task.FromResult("OK");},log).GetAwaiter().GetResult();
 if(log.Count!=3||!log[0].Contains("Failed")||!log[2].EndsWith("OK"))return false;
 log.Clear();
 RunQueue(queue,(p,i)=>Task.FromResult("Cancelled"),log).GetAwaiter().GetResult();
 return log.Count==3&&log[2].EndsWith("Not started");
 }
}

