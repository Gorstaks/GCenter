using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Windows.Controls;

public class Repo {public string name,description,language,pushed_at;public string[] topics;}

partial class Center {
 static string cache=Path.Combine(Path.GetDirectoryName(pins),"github.json");
 static string stamp=Path.Combine(Path.GetDirectoryName(pins),"github.stamp");
 // Anonymous API quota is 60/hour per IP and a refresh costs one call per installed app,
 // so update checks are throttled: a successful refresh stamps github.stamp and within
 // CheckEvery the cached catalog is served instead of calling the API again.
 static readonly TimeSpan CheckEvery=TimeSpan.FromHours(6);
 static bool Throttled(){
 try{
 if(!File.Exists(stamp)||!File.Exists(cache))return false;
 var t=DateTime.Parse(File.ReadAllText(stamp).Trim(),System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.RoundtripKind);
 if(DateTime.UtcNow-t>=CheckEvery)return false;
 // A cache written before topics were added (0.9.x) groups every project into
 // Other and leaves the tabs empty; treat it as stale so a fresh catalog is fetched.
 var saved=new JavaScriptSerializer().Deserialize<Repo[]>(File.ReadAllText(cache));
 return saved!=null&&saved.Length>0&&saved[0].topics!=null;
 }catch(Exception){return false;}
 }
 static string authToken;
 static readonly Dictionary<string,string[]> etags=new Dictionary<string,string[]>();
 // A token raises the API quota from 60/hour per IP to 5000/hour per user. Set GH_TOKEN
 // (or GITHUB_TOKEN) in the environment; without one the calls stay anonymous.
 static string Token(){
 if(authToken==null){
 authToken=(Environment.GetEnvironmentVariable("GH_TOKEN")??"").Trim();
 if(authToken.Length==0)authToken=(Environment.GetEnvironmentVariable("GITHUB_TOKEN")??"").Trim();
 }
 return authToken;
 }
 static T Fetch<T>(string endpoint){
 var req=(HttpWebRequest)WebRequest.Create("https://api.github.com/"+endpoint);
 req.UserAgent="GCenter/0.5";req.Timeout=12000;req.ReadWriteTimeout=12000;
 if(Token().Length>0)req.Headers["Authorization"]="Bearer "+Token();
 // Conditional requests: a 304 answer does not count against the rate limit, so repeat
 // update checks are free. ETags live for the session; the repo list cache (github.json)
 // already covers restarts.
 string[] prior=null;
 etags.TryGetValue(endpoint,out prior);
 if(prior!=null&&prior[0].Length>0)req.Headers["If-None-Match"]=prior[0];
 try{
 using(var response=req.GetResponse())
 using(var reader=new StreamReader(response.GetResponseStream())){
 var body=reader.ReadToEnd();
 var etag=response.Headers["ETag"];
 if(!string.IsNullOrEmpty(etag))etags[endpoint]=new[]{etag,body};
 return new JavaScriptSerializer().Deserialize<T>(body);
 }
 }catch(WebException we){
 var resp=we.Response as HttpWebResponse;
 if(resp!=null&&resp.StatusCode==HttpStatusCode.NotModified&&prior!=null)
 return new JavaScriptSerializer().Deserialize<T>(prior[1]);
 throw;
 }
 }
 static string GetText(string url){
 var req=(HttpWebRequest)WebRequest.Create(url);
 req.UserAgent="GCenter/0.5";req.Timeout=12000;req.ReadWriteTimeout=12000;
 using(var response=req.GetResponse())
 using(var reader=new StreamReader(response.GetResponseStream()))
 return reader.ReadToEnd();
 }
 // The catalog ships in this repo and is served by GitHub's CDN - no API quota needed.
 // Regenerate catalog.json when projects are added or renamed.
 static Repo[] Download(){
 var repos=new JavaScriptSerializer().Deserialize<Repo[]>(GetText("https://raw.githubusercontent.com/Gorstaks/GCenter/main/catalog.json"));
 if(repos==null||repos.Length==0)throw new IOException("Empty catalog");
 return repos;
 }
 // Update checks avoid the rate-limited API. The /releases/latest redirect exposes the
 // tag, the expanded_assets page lists the files, and SHA256SUMS.txt (when the release
 // publishes one) provides the digests Packages.Verify enforces. A release without a
 // sums file falls back to one API call per app per check window.
 static Latest LatestRelease(string name){
 string tag=null;
 var head=(HttpWebRequest)WebRequest.Create("https://github.com/Gorstaks/"+name+"/releases/latest");
 head.UserAgent="GCenter/0.5";head.Timeout=12000;head.ReadWriteTimeout=12000;head.AllowAutoRedirect=false;
 using(var resp=head.GetResponse()){
 var loc=resp.Headers["Location"];
 if(loc!=null)tag=loc.Substring(loc.LastIndexOf('/')+1);
 }
 if(string.IsNullOrEmpty(tag))throw new IOException("No latest release for "+name);
 var byName=new Dictionary<string,Asset>(StringComparer.Ordinal);
 foreach(Match m in Regex.Matches(GetText("https://github.com/Gorstaks/"+name+"/releases/expanded_assets/"+Uri.EscapeDataString(tag)),
 "/Gorstaks/"+Regex.Escape(name)+"/releases/download/"+Regex.Escape(tag)+"/([^\"?#]+)")){
 var file=m.Groups[1].Value;
 if(!byName.ContainsKey(file))byName[file]=new Asset{name=file,browser_download_url="https://github.com/Gorstaks/"+name+"/releases/download/"+tag+"/"+file};
 }
 try{
 foreach(var line in GetText("https://github.com/Gorstaks/"+name+"/releases/download/"+Uri.EscapeDataString(tag)+"/SHA256SUMS.txt").Split('\n')){
 var parts=line.Trim().Split(new[]{"  "," "},StringSplitOptions.RemoveEmptyEntries);
 Asset a;
 if(parts.Length==2&&parts[0].Length==64&&byName.TryGetValue(parts[1].TrimStart('*'),out a))a.digest="sha256:"+parts[0].ToLowerInvariant();
 }
 }catch(WebException){}catch(IOException){}
 var latest=new Latest{tag_name=tag,assets=byName.Values.ToArray()};
 if(latest.assets.Length==0||latest.assets.Any(a=>string.IsNullOrEmpty(a.digest)))
 return Fetch<Latest>("repos/Gorstaks/"+name+"/releases/latest");
 return latest;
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
 p.Topics=r.topics;
 p.Group=GroupOf(r);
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
 if(Throttled()){
 Get<TextBlock>("Stats").Text=all.Count+" projects   /   Cached (update checks limited to every 6 hours)";
 return true;
 }
 Get<TextBlock>("Stats").Text=all.Count+" projects   /   Syncing";
 try{
 var repos=await Task.Run(()=>Download());
 Populate(repos,"GitHub");
 try{Directory.CreateDirectory(Path.GetDirectoryName(cache));File.WriteAllText(cache,new JavaScriptSerializer().Serialize(repos));File.WriteAllText(stamp,DateTime.UtcNow.ToString("o"));}catch(Exception){}
 foreach(var p in all.Where(v=>v.Installed!=null||v==Current).OrderByDescending(v=>v.Kind=="Self").ToArray()){
 try{
 if(backgroundBusy&&backgroundCancel.IsCancellationRequested)return true;
 var latest=await Task.Run(()=>LatestRelease(p.Name));
 p.CheckedRelease=latest;p.CheckedAt=DateTime.UtcNow;ApplyRelease(p,latest);
 }catch(Exception){if(p.Kind!="Image"){p.Status="Release unknown";p.Action="Retry check";}}
 }
 Filter();Get<TextBlock>("Stats").Text=all.Count+" projects   /   GitHub   /   "+all.Count(p=>p.Status=="Update")+" updates";
 return true;
 }catch(Exception e){Get<TextBlock>("Stats").Text=all.Count+" projects   /   Offline copy";Get<TextBlock>("Stats").ToolTip=e.Message;return false;}

 }
}





