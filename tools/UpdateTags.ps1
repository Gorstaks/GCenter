$ErrorActionPreference='Stop'
# Latest release tag per repository. Own, non-archived repositories without an installable
# release are marked "source": GCenter installs package projects among them from the source
# archive. news-portal's monthly article archives are data, not an installable release.
# The query is passed from a file so the quotes survive Windows PowerShell 5.1.
$query=New-TemporaryFile
try{
 Set-Content $query 'query {user(login:"Gorstaks"){repositories(first:100,privacy:PUBLIC){nodes{name isFork isArchived latestRelease{tagName releaseAssets(first:50){nodes{name}}}}}}}'
 $response=gh api graphql -F "query=@$query" | Out-String | ConvertFrom-Json
}finally{Remove-Item $query}
if(!$response.data.user.repositories.nodes){throw 'Cannot refresh release snapshot'}
$tags=[ordered]@{}
foreach($repo in $response.data.user.repositories.nodes | Sort-Object name){
 $assets=@($repo.latestRelease.releaseAssets.nodes | ForEach-Object name)
 $archiveOnly=$assets.Count -gt 0 -and !($assets | Where-Object { $_ -notmatch '^articles-\d{4}-\d{2}(-part\d+)?\.jsonl\.gz$' })
 if($repo.latestRelease -and !$archiveOnly){$tags[$repo.name]=$repo.latestRelease.tagName}
 elseif(!$repo.isFork -and !$repo.isArchived){$tags[$repo.name]='source'}
}
$tags | ConvertTo-Json | Set-Content "$PSScriptRoot/../src/tags.json" -Encoding utf8
