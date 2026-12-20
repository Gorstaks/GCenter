$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /optimize+ /out:GCenter.exe /resource:Main.xaml,Main.xaml "/lib:$fx\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll /resource:seed.json,seed.json /r:System.Web.Extensions.dll Center.cs GitHub.cs Packages.cs Transfer.cs SystemInfo.cs ReleaseVersions.cs
if ($LASTEXITCODE) {throw 'Build failed'}




