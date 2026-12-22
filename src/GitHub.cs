using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Windows.Controls;

public class Repo {public string name,description,language,pushed_at;}

partial class Center {
 static string cache=Path.Combine(Path.GetDirectoryName(pins),"github.json");
 static T Fetch<T>(string endpoint){
 var req=(HttpWebRequest)WebRequest.Create("https://api.github.com/"+endpoint);
 req.UserAgent="GCenter/0.5";req.Timeout=12000;req.ReadWriteTimeout=12000;
 using(var response=req.GetResponse())
 using(var reader=new StreamReader(response.GetResponseStream()))
 return new JavaScriptSerializer().Deserialize<T>(reader.ReadToEnd());
 }
 static Repo[] Download(){
 var repos=new List<Repo>();
 for(int page=1;;page++){
 var batch=Fetch<Repo[]>("users/Gorstaks/repos?per_page=100&page="+page);
 repos.AddRange(batch);if(batch.Length<100)break;
 }
 if(repos.Count==0)throw new IOException("Empty catalog");
 return repos.ToArray();
 }
 static void Populate(Repo[] repos,string state){
 Dictionary<string,string> tags;
 using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("tags.json")))
 tags=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(reader.ReadToEnd());
 Dictionary<string,Repo> defaults;
 using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("seed.json")))
 defaults=new JavaScriptSerializer().Deserialize<Repo[]>(reader.ReadToEnd()).ToDictionary(x=>x.name,StringComparer.OrdinalIgnoreCase);
 all.Clear();
 foreach(var r in repos.OrderBy(x=>x.name)){
 if(!System.Text.RegularExpressions.Regex.IsMatch(r.name,@"^[A-Za-z0-9_][A-Za-z0-9_.-]*$"))continue;
 var p=new Project{Name=r.name,Dir="https://github.com/Gorstaks/"+r.name,Doc=r.description,Language=r.language??"Repository",Date=(r.pushed_at??"").Split('T')[0]};
 p.Group=(categories.FirstOrDefault(c=>In(c,p.Name))??"Other").Split(' ')[0];
 Repo fallback;
 if(defaults.TryGetValue(p.Name,out fallback)&&(string.IsNullOrWhiteSpace(p.Doc)||
 System.Text.RegularExpressions.Regex.IsMatch(p.Doc,@"(?:,|\s(?:in|with|and|the|of|for|to))\s*$")))p.Doc=fallback.description;
 tags.TryGetValue(p.Name,out p.Bundled);
 p.Release=p.Dir+"/releases";
 LocalVersion(p);
 if(p.Kind!="Image"&&p.Kind!="Self"&&p.Installed==null){
 if(tags.ContainsKey(p.Name)){
 p.Status="Available";
 p.Action=p.Kind=="System tool"||p.Kind=="Package"?"Install package":"Install";
 }else{p.Status="No bundled release";p.Action="Check release";}
 }
 all.Add(p);
 }
 Get<TextBlock>("Stats").Text=all.Count+" projects   /   "+state;Filter();
 }
 static void Seed(){
 var json=new JavaScriptSerializer();
 try{if(File.Exists(cache)){var saved=json.Deserialize<Repo[]>(File.ReadAllText(cache));if(saved.Length>0){Populate(saved,"Cached");return;}}}catch(Exception){}
 using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("seed.json")))
 Populate(json.Deserialize<Repo[]>(reader.ReadToEnd()),"Bundled");
 }
 static async void Scan(){if(backgroundBusy)return;Seed();try{await RefreshCatalog();}finally{Btn("UpdateAll").IsEnabled=true;Btn("Refresh").IsEnabled=true;}}
 static async Task<bool> RefreshCatalog(){
 Btn("UpdateAll").IsEnabled=false;Btn("Refresh").IsEnabled=false;
 Get<TextBlock>("Stats").Text=all.Count+" projects   /   Syncing";
 try{
 var repos=await Task.Run(()=>Download());
 Populate(repos,"GitHub");
 try{Directory.CreateDirectory(Path.GetDirectoryName(cache));File.WriteAllText(cache,new JavaScriptSerializer().Serialize(repos));}catch(Exception){}
 foreach(var p in all.Where(v=>v.Installed!=null||v==Current).OrderByDescending(v=>v.Kind=="Self").ToArray()){
 try{
 if(backgroundBusy&&backgroundCancel.IsCancellationRequested)return true;
 var latest=await Task.Run(()=>Fetch<Latest>("repos/Gorstaks/"+p.Name+"/releases/latest"));
 p.CheckedRelease=latest;p.CheckedAt=DateTime.UtcNow;ApplyRelease(p,latest);
 }catch(Exception){if(p.Kind!="Image"){p.Status="Release unknown";p.Action="Retry check";}}
 }
 Filter();Get<TextBlock>("Stats").Text=all.Count+" projects   /   GitHub   /   "+all.Count(p=>p.Status=="Update")+" updates";
 return true;
 }catch(Exception e){Get<TextBlock>("Stats").Text=all.Count+" projects   /   Offline copy";Get<TextBlock>("Stats").ToolTip=e.Message;return false;}

 }
}





