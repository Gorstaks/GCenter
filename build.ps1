param([switch]$StampOnly)
$ErrorActionPreference='Stop'
$v=(Get-Content "$PSScriptRoot\version.txt" -Raw).Trim()
if($v -notmatch '^\d+\.\d+\.\d+$'){throw "version.txt is not MAJOR.MINOR.PATCH: '$v'"}
function Stamp($path,$pattern,$replacement){
 $text=[IO.File]::ReadAllText($path)
 if(![regex]::IsMatch($text,$pattern)){throw "Version marker not found in $path"}
 $next=[regex]::Replace($text,$pattern,$replacement)
 if($next -cne $text){[IO.File]::WriteAllText($path,$next)}
}
Stamp "$PSScriptRoot\src\Center.cs" '(?<=AssemblyVersion\(")[\d.]+(?="\))' "$v.0"
Stamp "$PSScriptRoot\src\Main.xaml" '(?<=Title="GCenter )[\d.]+(?=")' $v
Stamp "$PSScriptRoot\.github\signpath\artifact.xml" '(?<=product-version=")[\d.]+(?=")' "$v.0"
if($StampOnly){"Stamped $v";return}
Push-Location $PSScriptRoot\src
try{
 $fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
 & "$fx\csc.exe" /nologo /target:winexe /optimize+ "/out:$PSScriptRoot\GCenter.exe" /win32icon:GCenter.ico /resource:GCenter.ico,GCenter.ico /r:Microsoft.CSharp.dll /resource:Main.xaml,Main.xaml "/lib:$fx\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll /resource:tags.json,tags.json /resource:seed.json,seed.json /r:System.Web.Extensions.dll /r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll /r:System.Drawing.dll,System.Windows.Forms.dll Center.cs Tray.cs Batch.cs GitHub.cs Managed.cs Install.cs Packages.cs Transfer.cs SystemInfo.cs ReleaseVersions.cs Uninstall.cs Maintenance.cs Removal.cs
 $code=$LASTEXITCODE
}finally{Pop-Location}
if($code){throw 'Build failed'}
