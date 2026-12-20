$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /optimize+ /out:GCenter.exe /win32icon:GCenter.ico /resource:GCenter.ico,GCenter.ico /r:Microsoft.CSharp.dll /resource:Main.xaml,Main.xaml "/lib:$fx\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll /resource:tags.json,tags.json /resource:seed.json,seed.json /r:System.Web.Extensions.dll /r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll /r:System.Drawing.dll,System.Windows.Forms.dll Center.cs Tray.cs Batch.cs GitHub.cs Managed.cs Install.cs Packages.cs Transfer.cs SystemInfo.cs ReleaseVersions.cs
if ($LASTEXITCODE) {throw 'Build failed'}









