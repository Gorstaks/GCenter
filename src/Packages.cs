using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;

public class Asset {
 public string name, browser_download_url, digest;
 public long size;
 public override string ToString(){return name+"   ("+(size/1048576d).ToString("0.##")+" MB)";}
 public bool Valid(string project){
 // Size may be unknown when the metadata came from the release page instead of the
 // API; the SHA-256 digest remains mandatory and is the integrity check.
 return Regex.IsMatch(name??"",@"\A[A-Za-z0-9_][A-Za-z0-9._+-]*\z") && size>=0 &&
 Regex.IsMatch(digest??"",@"\Asha256:[a-f0-9]{64}\z") &&
 Regex.IsMatch(browser_download_url??"",@"\Ahttps://github\.com/Gorstaks/"+Regex.Escape(project)+@"/releases/download/[^/?#]+/"+Regex.Escape(name)+@"\z");
 }
}
public class Latest {
 public string tag_name;
 public Asset[] assets;
 public Asset Setup(string project){
 string v=tag_name.TrimStart('v','V'),file;
 switch(project){
 case "Ceprkac": case "GBrowser": file=project+"-"+v+"-Setup.exe";break;
 case "GTalk":file="GTalk-Flutter-Setup.exe";break;
 case "Gnyida":file="GnyidaSetup-"+v+".exe";break;
 case "GIDE":file="GIDE-Setup-"+v+".exe";break;
 case "Behavedr":file="Behavedr-Setup-"+v+"-win-x64.exe";break;
 default:return null;
 }
 return assets.FirstOrDefault(a=>a.Valid(project)&&a.name==file);
 }
}
public static class Packages {
 public static void Verify(string path,Asset asset){
 using(var file=File.OpenRead(path))
 using(var sha=SHA256.Create()){
 if((asset.size>0&&file.Length!=asset.size)||"sha256:"+BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=asset.digest)
 throw new InvalidDataException("Release size or SHA-256 mismatch.");
 }
 }
 public static void Download(string project,Asset asset,string path,Action<int> progress,CancellationToken cancel){
 if(!asset.Valid(project)||Path.GetFileName(path)!=asset.name)throw new InvalidDataException("Unexpected file or URL.");
 string tmp=path+"."+Guid.NewGuid().ToString("N")+".part";
 try{
 var req=(HttpWebRequest)WebRequest.Create(asset.browser_download_url);
 req.UserAgent="GCenter/0.4";req.Timeout=30000;req.ReadWriteTimeout=30000;
 using(cancel.Register(req.Abort))
 using(var response=req.GetResponse())
 using(var source=response.GetResponseStream())
 using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
 string host=response.ResponseUri.Host;
 if(response.ResponseUri.Scheme!="https"||(host!="github.com"&&!host.EndsWith(".githubusercontent.com",StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Unexpected release host.");
 long expected=asset.size>0?asset.size:response.ContentLength;
 byte[] buffer=new byte[81920];int count,last=-1;long total=0;
 while((count=source.Read(buffer,0,buffer.Length))>0){
 cancel.ThrowIfCancellationRequested();
 total+=count;if(asset.size>0&&total>asset.size)throw new InvalidDataException("Release size mismatch.");
 output.Write(buffer,0,count);
 if(expected>0){int percent=(int)(100d*total/expected);if(percent!=last&&progress!=null){progress(percent);last=percent;}}
 }}
 Verify(tmp,asset);
 cancel.ThrowIfCancellationRequested();
 File.Move(tmp,path);
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}

