using System;
public static class ReleaseVersions {
 public static Version Number(string s){
 Version v;
 return s!=null && Version.TryParse(s.Trim(),out v)?new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision)):null;
 }
 public static string Decision(string installed,string package){
 var a=Number(installed);var b=Number(package);
 if(installed==null)return "Install";
 if(a==null||b==null)return "Review";
 return b>a?"Update":b==a?"Current":"Newer installed";
 }
}
