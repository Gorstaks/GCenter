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
public class SourceCommit {public string sha;public SourceCommitInfo commit;}
public class SourceCommitInfo {public SourcePerson committer;}
public class SourcePerson {public string date;}
public class SourceTree {public bool truncated;public SourceTreeEntry[] tree;}
public class SourceTreeEntry {public string path,type,sha;}

partial class Center {
 // Last good catalog, shown at startup and when GitHub cannot be reached.
 static string cache=Path.Combine(Path.GetDirectoryName(pins),"github.json");
 // Update checks are not throttled: the catalog and release checks go through GitHub's CDN and
 // release pages, which have no API quota. The rate-limited API (60/hour per IP anonymously) is
 // only the fallback in LatestRelease, and its ETag conditional requests make repeats free.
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
 // publishes one) provides the digests Packages.Verify enforces. The API is the fallback:
 // used only when that route fails or the release has no sums file.
 // tags.json marks repositories without a release as "source": package projects among them
 // install from the GitHub source archive of the latest commit instead of a release asset.
 static bool FromSource(Project p){return p.Bundled=="source"&&p.Kind=="Package";}
 static bool Offered(Project p){return p.Kind=="Self"||(p.Bundled!=null&&(p.Bundled!="source"||p.Kind=="Package"));}
 static Latest Check(Project p){return FromSource(p)?SourceRelease(p.Name):LatestRelease(p.Name);}
 // The version is the commit time (yyyy.M.d.HHmm, UTC) so later commits compare as updates
 // and replace package versions installed from the former 0.0.x releases.
 static Latest SourceRelease(string name){
 var c=Fetch<SourceCommit>("repos/Gorstaks/"+name+"/commits/HEAD");
 if(c==null||c.sha==null||!Regex.IsMatch(c.sha,@"\A[a-f0-9]{40}\z")||c.commit==null||c.commit.committer==null)throw new IOException("No source commit for "+name);
 var t=Fetch<SourceTree>("repos/Gorstaks/"+name+"/git/trees/"+c.sha+"?recursive=1");
 if(t==null||t.tree==null||t.truncated)throw new IOException("Source file list unavailable for "+name);
 var blobs=new Dictionary<string,string>(StringComparer.Ordinal);
 foreach(var e in t.tree)if(e.type=="blob")blobs[e.path]=e.sha;
 var when=DateTime.Parse(c.commit.committer.date,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AdjustToUniversal);
 return new Latest{tag_name=when.ToString("yyyy.M.d.",System.Globalization.CultureInfo.InvariantCulture)+(when.Hour*100+when.Minute),
 assets=new[]{new Asset{name=name+"-"+c.sha.Substring(0,7)+".zip",browser_download_url="https://codeload.github.com/Gorstaks/"+name+"/zip/"+c.sha,commit=c.sha,blobs=blobs}}};
 }
 static Latest LatestRelease(string name){
 Latest viaPages=null;
 try{viaPages=LatestFromReleasePages(name);}catch(WebException){}catch(IOException){}
 return viaPages??Fetch<Latest>("repos/Gorstaks/"+name+"/releases/latest");
 }
 // Null when the release lists no files or a file has no published digest.
 static Latest LatestFromReleasePages(string name){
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
 if(latest.assets.Length==0||latest.assets.Any(a=>string.IsNullOrEmpty(a.digest)))return null;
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
 // Projects missing from the release snapshot (tags.json), and non-package projects
 // without a release, are listed for reference with no install or update action.
 if(p.Kind!="Image"&&!Offered(p)){p.Status="No release";p.Action=null;}
 else if(p.Kind!="Image"&&p.Kind!="Self"&&p.Installed==null){
 p.Status="Available";
 p.Action=p.Kind=="System tool"||p.Kind=="Package"?"Install package":"Install";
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
 foreach(var p in all.Where(v=>(v.Installed!=null||v==Current)&&Offered(v)).OrderByDescending(v=>v.Kind=="Self").ToArray()){
 try{
 if(backgroundBusy&&backgroundCancel.IsCancellationRequested)return true;
 var latest=await Task.Run(()=>Check(p));
 p.CheckedRelease=latest;p.CheckedAt=DateTime.UtcNow;ApplyRelease(p,latest);
 }catch(Exception){if(p.Kind!="Image"){p.Status="Release unknown";p.Action="Retry check";}}
 }
 Filter();Get<TextBlock>("Stats").Text=all.Count+" projects   /   GitHub   /   "+all.Count(p=>p.Status=="Update")+" updates";
 return true;
 }catch(Exception e){Get<TextBlock>("Stats").Text=all.Count+" projects   /   Offline copy";Get<TextBlock>("Stats").ToolTip=e.Message;return false;}

 }
}





