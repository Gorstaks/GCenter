$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/../src/Packages.cs","$PSScriptRoot/../src/Managed.cs","$PSScriptRoot/../src/ReleaseVersions.cs" -CompilerOptions '/nowarn:SYSLIB0014'
$response=gh api graphql -f query='query {user(login:"Gorstaks"){repositories(first:100,privacy:PUBLIC){nodes{name latestRelease{tagName releaseAssets(first:100){nodes{name digest downloadUrl size}}}}}}}' | ConvertFrom-Json
if(!$response.data.user.repositories.nodes){throw 'Missing catalog'}
$results=foreach($repo in $response.data.user.repositories.nodes){
 if(!$repo.latestRelease){continue}
 $r=[Latest]::new()
 $r.tag_name=$repo.latestRelease.tagName
 $r.assets=@($repo.latestRelease.releaseAssets.nodes | ForEach-Object {[Asset]@{name=$_.name;digest=$_.digest;size=$_.size;browser_download_url=$_.downloadUrl}})
 if($repo.name -eq 'GorstakOS'){continue}
 $asset=[Managed]::Pick($repo.name,$r)
 # Same rule as tools\UpdateTags.ps1: a release with no file named after the repository
 # (news-portal article archives, C's Antivirus tool) is not a GCenter package.
 if(!($r.assets | Where-Object { $_ -and $_.name -and $_.name.StartsWith($repo.name,[StringComparison]::OrdinalIgnoreCase) })){
   if($asset){throw "$($repo.name) release must not be selected for installation"}
   continue
 }
 if(!$asset){throw "No match for $($repo.name)"}
 [Managed]::Kind($repo.name)
}
$results | Group-Object | Select-Object Name,Count
$root=New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N')))
$current=Join-Path $root 'old.txt'
$stage=Join-Path $root 'next.txt'
[IO.File]::WriteAllText($current,'old')
[IO.File]::WriteAllText($stage,'next')
try{[Managed]::ReplaceBuild($current,$stage,{throw 'restart failed'})}catch{if($_.Exception.Message -notmatch 'restart failed'){throw}}
if([IO.File]::ReadAllText($current) -ne 'old'){throw 'Rollback failed'}
$backup=[Managed]::ReplaceBuild($current,$stage,{})
if([IO.File]::ReadAllText($current) -ne 'next' -or [IO.File]::ReadAllText($backup) -ne 'old'){throw 'Replacement failed'}
foreach($ver in '1.0','1.1'){
 $id=[guid]::NewGuid().ToString('N')
 $folder=New-Item -ItemType Directory -Path (Join-Path $root $id)
 $archive=Join-Path $root "$id.zip"

 $zip=[IO.Compression.ZipFile]::Open($archive,'Create')
 $null=$zip.CreateEntry('folder/test.txt')
 $zip.Dispose()
 [Managed]::Extract($archive,$folder.FullName,{})
 [Managed]::Commit($root.FullName,$id,$ver)
 $version=$null
 $restored=[Managed]::Restore($root.FullName,[ref]$version)
 if($version -ne $ver -or $restored -ne $folder.FullName){throw 'Receipt error'}
}
$evil=Join-Path $root 'invalid.zip'
$zip=[IO.Compression.ZipFile]::Open($evil,'Create')
$null=$zip.CreateEntry('../escape.txt')
$zip.Dispose()
try{[Managed]::Extract($evil,$folder.FullName,{});throw 'Traversal accepted'}catch{if($_.Exception.Message -notmatch 'Unsafe archive entry'){throw}}
# Names that differ only by case: identical twins are skipped, different ones are refused.
foreach($case in @(@{b='same';ok=$true},@{b='other';ok=$false})){
 $twin=Join-Path $root ([guid]::NewGuid().ToString('N')+'.zip')
 $z=[IO.Compression.ZipFile]::Open($twin,'Create')
 foreach($pair in @(@('x/a.txt','same'),@('x/A.txt',$case.b))){$w=New-Object IO.StreamWriter($z.CreateEntry($pair[0]).Open());$w.Write($pair[1]);$w.Dispose()}
 $z.Dispose()
 $dest=New-Item -ItemType Directory -Path (Join-Path $root ([guid]::NewGuid().ToString('N')))
 $failed=$false;try{[Managed]::Extract($twin,$dest.FullName,{})}catch{if($_.Exception.Message -notmatch 'letter case'){throw};$failed=$true}
 if($failed -eq $case.ok){throw "Case twin handling failed ($($case.b))"}
}
# Source archives: every file must match the commit's git blob IDs ("hi`n" is 45b983be...).
$commit='0123456789abcdef0123456789abcdef01234567'
function New-SourceZip($path,$files){
 $z=[IO.Compression.ZipFile]::Open($path,'Create')
 foreach($k in $files.Keys){$w=New-Object IO.StreamWriter($z.CreateEntry("Demo-$commit/$k").Open());$w.Write($files[$k]);$w.Dispose()}
 $z.Dispose()
}
function New-SourceAsset{[Asset]@{name='Demo-0123456.zip';browser_download_url="https://codeload.github.com/Gorstaks/Demo/zip/$commit";commit=$commit;blobs=[Collections.Generic.Dictionary[string,string]]::new()}}
$src=New-SourceAsset; $src.blobs['docs/a.txt']='45b983be36b73c0788dc9cbcb76cbb80fc7bb057'
if(!$src.Valid('Demo') -or $src.Valid('Other')){throw 'Source asset validation failed'}
$good=Join-Path $root 'good.zip'; New-SourceZip $good @{'docs/a.txt'="hi`n"}
[Packages]::Verify($good,$src)
$srcFolder=New-Item -ItemType Directory -Path (Join-Path $root 'source')
[Managed]::Extract($good,$srcFolder.FullName,{}); [Managed]::Unwrap($srcFolder.FullName)
if(!(Test-Path (Join-Path $srcFolder.FullName 'docs\a.txt'))){throw 'Source archive not unwrapped'}
foreach($case in @(@{f=@{'docs/a.txt'="hi!`n"};m='does not match'},@{f=@{'docs/a.txt'="hi`n";'extra.txt'='x'};m='not in the commit'},@{f=@{'docs/b.txt'="hi`n"};m='not in the commit'})){
 $bad=Join-Path $root ([guid]::NewGuid().ToString('N')+'.zip'); New-SourceZip $bad $case.f
 try{[Packages]::Verify($bad,$src);throw 'Bad source archive accepted'}catch{if($_.Exception.InnerException.Message -notmatch $case.m -and $_.Exception.Message -notmatch $case.m){throw}}
}
$src.blobs['docs/missing.txt']='45b983be36b73c0788dc9cbcb76cbb80fc7bb057'
try{[Packages]::Verify($good,$src);throw 'Incomplete source archive accepted'}catch{if($_.Exception.Message -notmatch 'missing files'){throw}}
if($root.Parent.FullName -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $root.Name -match '^[a-f0-9]{32}$'){Remove-Item -LiteralPath $root.FullName -Recurse -Force}
'Managed installation, update, traversal rejection, replacement and rollback passed.'
