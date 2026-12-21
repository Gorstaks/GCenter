$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/../src/Removal.cs","$PSScriptRoot/../src/Managed.cs","$PSScriptRoot/../src/ReleaseVersions.cs","$PSScriptRoot/../src/Packages.cs" -CompilerOptions '/nowarn:SYSLIB0014'
function Check($ok,$msg){if(!$ok){throw "FAILED: $msg"}}

# Uninstall command parsing
$f=$null;$a=$null
Check ([Removal]::Parse('"C:\Program Files\App\unins000.exe" /SILENT',[ref]$f,[ref]$a)) 'quoted'
Check ($f -eq 'C:\Program Files\App\unins000.exe' -and $a -eq '/SILENT') 'quoted parts'
Check ([Removal]::Parse('C:\Apps\x\uninstall.exe /S',[ref]$f,[ref]$a)) 'unquoted'
Check ($f -eq 'C:\Apps\x\uninstall.exe' -and $a -eq '/S') 'unquoted parts'
Check ([Removal]::Parse('MsiExec.exe /X{ABC}',[ref]$f,[ref]$a) -and $f -eq 'MsiExec.exe' -and $a -eq '/X{ABC}') 'msiexec'
Check (-not [Removal]::Parse('',[ref]$f,[ref]$a)) 'empty'
Check (-not [Removal]::Parse('rundll32 something',[ref]$f,[ref]$a)) 'no exe'

# Installed app name matching
foreach($t in 'Gnyida','Gnyida 4.2.1','gnyida version 4.2','Gnyida v4.2.1','Gnyida 4.2.1 (x64)','GTalk Flutter','GTalk Flutter 1.0.3'){
 $n=if($t -like 'GTalk*'){'GTalk Flutter'}else{'Gnyida'}
 Check ([Removal]::TitleMatches($t,$n)) "title '$t'"
}
foreach($t in 'Gnyida Agent','Gnyida4','GnyidaSetup','My Gnyida',''){ Check (-not [Removal]::TitleMatches($t,'Gnyida')) "reject '$t'" }

# Path containment
Check ([Removal]::Inside('C:\a\Apps','C:\a\Apps\x')) 'inside'
Check (-not [Removal]::Inside('C:\a\Apps','C:\a\Apps')) 'root itself'
Check (-not [Removal]::Inside('C:\a\Apps','C:\a\Apps2\x')) 'sibling prefix'
Check (-not [Removal]::Inside('C:\a\Apps','C:\a\Apps\..\x')) 'traversal'

# Versions: commit, history, switch back, prune
$root=New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N')))
try{
 $ids=@{}
 foreach($v in '1.0','1.1','1.2'){
  $id=[guid]::NewGuid().ToString('N');$ids[$v]=$id
  $d=New-Item -ItemType Directory -Path (Join-Path $root $id);[IO.File]::WriteAllText("$d\f.txt",$v)
  [Managed]::Commit($root.FullName,$id,$v)
 }
 $ver=$null
 Check ([Managed]::Restore($root.FullName,[ref]$ver) -eq (Join-Path $root $ids['1.2']) -and $ver -eq '1.2') 'current is 1.2'
 $prev=[Managed]::Previous($root.FullName,[ref]$ver)
 Check ($prev -eq (Join-Path $root $ids['1.1']) -and $ver -eq '1.1') 'previous is 1.1'
 [Managed]::Commit($root.FullName,$ids['1.1'],'1.1')
 Check ([Managed]::Restore($root.FullName,[ref]$ver) -eq (Join-Path $root $ids['1.1'])) 'switched to 1.1'
 Check ([Managed]::OldFolders($root.FullName).Count -eq 2) 'two old folders'
 Check ([Managed]::Prune($root.FullName) -eq 2) 'pruned two'
 Check (Test-Path (Join-Path $root $ids['1.1'])) 'active kept'
 Check (-not (Test-Path (Join-Path $root $ids['1.0']))) 'old removed'
 Check ($null -eq [Managed]::Previous($root.FullName,[ref]$ver)) 'no previous after prune'
 Remove-Item (Join-Path $root 'current.txt')
 Check ([Managed]::OldFolders($root.FullName).Count -eq 0) 'broken install is never pruned'
 Check ([Managed]::Size($root.FullName) -gt 0) 'size'

 # Installer detection
 $fake=@{inno=[Text.Encoding]::ASCII.GetBytes('MZ....Inno Setup Setup Data (6.2.2)....');nsis=[Text.Encoding]::ASCII.GetBytes('MZ....Nullsoft Install System v3.08....');burn=[Text.Encoding]::ASCII.GetBytes('MZ..WixBurn..')}
 foreach($k in $fake.Keys){
  $p=Join-Path $root "$k.exe";[IO.File]::WriteAllBytes($p,$fake[$k])
  Check ([Managed]::InstallerType($p) -eq $k) "detect $k"
 }
 # signature spanning the 1 MB read boundary
 $big=New-Object byte[] (1MB+100);$sig=[Text.Encoding]::ASCII.GetBytes('Nullsoft Install System')
 [Array]::Copy($sig,0,$big,1MB-10,$sig.Length);$bp=Join-Path $root 'big.exe';[IO.File]::WriteAllBytes($bp,$big)
 Check ([Managed]::InstallerType($bp) -eq 'nsis') 'signature across buffer boundary'
 $unk=Join-Path $root 'unknown.exe';[IO.File]::WriteAllBytes($unk,[byte[]](1..50))
 Check ($null -eq [Managed]::Silent($unk,'X',(Join-Path $root 'none.txt'))) 'unknown installer'
 Check ([Managed]::Silent((Join-Path $root 'nsis.exe'),'X',(Join-Path $root 'none.txt')).Args -eq '/S') 'nsis args'
 $ov=Join-Path $root 'silent-args.txt';[IO.File]::WriteAllText($ov,"X=/custom`n")
 Check ([Managed]::Silent($unk,'x',$ov).Args -eq '/custom') 'override args'
}finally{
 if($root.Parent.FullName -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $root.Name -match '^[a-f0-9]{32}$'){Remove-Item -LiteralPath $root.FullName -Recurse -Force}
}
'Uninstall parsing, containment, version switching, pruning and installer detection passed.'
