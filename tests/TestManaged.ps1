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
 if($repo.name -eq 'news-portal' -and $r.assets.Count -gt 0 -and
    !($r.assets | Where-Object { $_.name -notmatch '^articles-\d{4}-\d{2}\.jsonl\.gz$' })){
   if($asset){throw 'Article archives must not be selected for installation'}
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
if($root.Parent.FullName -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $root.Name -match '^[a-f0-9]{32}$'){Remove-Item -LiteralPath $root.FullName -Recurse -Force}
'Managed installation, update, traversal rejection, replacement and rollback passed.'
