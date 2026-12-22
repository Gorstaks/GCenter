$ErrorActionPreference='Stop'
$repos=@()
for($page=1;;$page++){
 $batch=Invoke-RestMethod "https://api.github.com/users/Gorstaks/repos?per_page=100&page=$page"
 $repos+=$batch
 if($batch.Count -lt 100){break}
}
if(!$repos.Count){throw 'Empty GitHub response'}
$previous=@{}
 foreach($repo in (Get-Content "$PSScriptRoot/../src/seed.json" -Raw -Encoding UTF8 | ConvertFrom-Json)){$previous[$repo.name]=$repo.description}
 foreach($repo in $repos){
 if($previous[$repo.name] -and ([string]::IsNullOrWhiteSpace($repo.description) -or $repo.description -cmatch '(?:,|\s(?:in|with|and|the|of|for|to))\s* name,description,language,pushed_at | ConvertTo-Json -Compress | Set-Content "$PSScriptRoot\..\src\seed.json" -Encoding utf8
)){
 $repo.description=$previous[$repo.name]
 }
 }
$repos | Select-Object name,description,language,pushed_at | ConvertTo-Json -Compress | Set-Content "$PSScriptRoot\..\src\seed.json" -Encoding utf8
