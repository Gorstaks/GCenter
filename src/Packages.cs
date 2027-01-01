using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

public class Asset {
 public string name, browser_download_url, digest;
 public long size;
 // Source archives (projects without a release): the commit the archive is pinned to and
 // the commit's file tree (path -> git blob SHA-1) that every extracted file must match.
 public string commit;
 public Dictionary<string,string> blobs;
 public override string ToString(){return commit!=null?name+"   (source)":name+"   ("+(size/1048576d).ToString("0.##")+" MB)";}
 public bool Valid(string project){
 if(commit!=null)
 return Regex.IsMatch(commit,@"\A[a-f0-9]{40}\z") && blobs!=null &&
 name==project+"-"+commit.Substring(0,7)+".zip" &&
 browser_download_url=="https://codeload.github.com/Gorstaks/"+project+"/zip/"+commit;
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
 if(asset.commit!=null){VerifySource(path,asset);return;}
 using(var file=File.OpenRead(path))
 using(var sha=SHA256.Create()){
 if((asset.size>0&&file.Length!=asset.size)||"sha256:"+BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=asset.digest)
 throw new InvalidDataException("Release size or SHA-256 mismatch.");
 }
 }
 // A GitHub source archive has no published checksum, so each file is checked against the
 // git blob ID GitHub reports for the pinned commit, and the file set must match the tree.
 static void VerifySource(string path,Asset asset){
 string root=asset.name.Substring(0,asset.name.Length-12)+"-"+asset.commit+"/";
 var seen=new HashSet<string>(StringComparer.Ordinal);
 using(var file=File.OpenRead(path))
 using(var zip=new ZipArchive(file,ZipArchiveMode.Read)){
 foreach(var entry in zip.Entries){
 if(!entry.FullName.StartsWith(root,StringComparison.Ordinal))throw new InvalidDataException("Unexpected source archive layout.");
 string rel=entry.FullName.Substring(root.Length),expected;
 if(rel.Length==0||rel.EndsWith("/"))continue;
 if(!asset.blobs.TryGetValue(rel,out expected))throw new InvalidDataException("Source archive has a file that is not in the commit: "+rel);
 if(entry.Length>536870912L)throw new InvalidDataException("Source file too large: "+rel);
 byte[] data;
 using(var input=entry.Open())using(var copy=new MemoryStream()){input.CopyTo(copy);data=copy.ToArray();}
 if(BlobId(data)!=expected)throw new InvalidDataException("Source file does not match the commit: "+rel);
 seen.Add(rel);
 }
 }
 if(seen.Count!=asset.blobs.Count)throw new InvalidDataException("Source archive is missing files from the commit.");
 }
 public static string BlobId(byte[] data){
 var header=Encoding.ASCII.GetBytes("blob "+data.Length+"\0");
 using(var sha=SHA1.Create()){
 sha.TransformBlock(header,0,header.Length,null,0);
 sha.TransformFinalBlock(data,0,data.Length);
 return BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant();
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
 if(response.ResponseUri.Scheme!="https"||(host!="github.com"&&host!="codeload.github.com"&&!host.EndsWith(".githubusercontent.com",StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Unexpected release host.");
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

