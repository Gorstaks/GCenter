$ErrorActionPreference='Stop'
if(!('Packages' -as [type])){Add-Type -Path "$PSScriptRoot/../src/Packages.cs" -CompilerOptions '/nowarn:SYSLIB0014'}
foreach($project in 'Gnyida','GTalk','Ceprkac','GBrowser','Behavedr','GIDE'){
 $data=Invoke-RestMethod "https://api.github.com/repos/Gorstaks/$project/releases/latest"
 $latest=[Latest]::new()
 $latest.tag_name=$data.tag_name
 $latest.assets=@($data.assets | ForEach-Object {[Asset]@{name=$_.name;digest=$_.digest;size=$_.size;browser_download_url=$_.browser_download_url}})
 $asset=$latest.Setup($project)
 if(!$asset -or $asset.Valid('WrongProject')){throw "Selection failed for $project"}
 $asset.name
}
$dir=New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()))
$file=Join-Path $dir.FullName $asset.name
try{
 [Packages]::Download('GIDE',$asset,$file,$null,[Threading.CancellationToken]::None)
 if("sha256:"+ (Get-FileHash $file).Hash.ToLowerInvariant() -ne $asset.digest){throw 'Digest mismatch'}
 $asset.digest='sha256:'+('0'*64)
 $bad=$false
 try{[Packages]::Verify($file,$asset)}catch{if($_.Exception.InnerException -is [IO.InvalidDataException]){$bad=$true}else{throw}}
 if(!$bad){throw 'Bad digest accepted'}
 'Verified live download and rejected bad checksum.'
}finally{
 if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}
 Remove-Item -LiteralPath $dir.FullName
}

