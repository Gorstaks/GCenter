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
 req.UserAgent="GCenter/0.4";req.Timeout=12000;req.ReadWriteTimeout=12000;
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
 all.Clear();
 foreach(var r in repos.OrderBy(x=>x.name)){
 if(!System.Text.RegularExpressions.Regex.IsMatch(r.name,@"^[A-Za-z0-9_][A-Za-z0-9_.-]*$"))continue;
 var p=new Project{Name=r.name,Dir="https://github.com/Gorstaks/"+r.name,Doc=r.description,Language=r.language??"Repository",Date=(r.pushed_at??"").Split('T')[0]};
 p.Group=(categories.FirstOrDefault(c=>In(c,p.Name))??"Other").Split(' ')[0];
 p.Release=p.Dir+"/releases";
 if(In("Ceprkac GBrowser GTalk GIDE Behavedr",p.Name))Detect(p);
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
 static async void Scan(){
 Btn("Refresh").IsEnabled=false;
 Get<TextBlock>("Stats").Text=all.Count+" projects   /   Syncing";
 try{
 var repos=await Task.Run(()=>Download());
 Populate(repos,"GitHub");
 try{Directory.CreateDirectory(Path.GetDirectoryName(cache));File.WriteAllText(cache,new JavaScriptSerializer().Serialize(repos));}catch(Exception){}
 foreach(var p in all.Where(v=>v.Status!=null).ToArray()){
 try{
 var latest=await Task.Run(()=>Fetch<Latest>("repos/Gorstaks/"+p.Name+"/releases/latest"));
 p.Package=latest.tag_name.TrimStart('v','V');
 p.Status=ReleaseVersions.Decision(p.Installed,p.Package);
 p.Action=latest.Setup(p.Name)==null?null:(p.Status=="Update"||p.Status=="Install"?p.Status:p.Name=="GTalk"?"Check installer":null);

 }catch(Exception){p.Status="Release unknown";}
 }
 Filter();Get<TextBlock>("Stats").Text=all.Count+" projects   /   GitHub   /   "+all.Count(p=>p.Status=="Update")+" updates";
 }catch(Exception e){Get<TextBlock>("Stats").Text=all.Count+" projects   /   Offline copy";Get<TextBlock>("Stats").ToolTip=e.Message;}
 finally{Btn("Refresh").IsEnabled=true;}
 }
}

