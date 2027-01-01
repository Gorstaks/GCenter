$ErrorActionPreference='Stop'
# Latest release tag per repository. A release counts only when a file in it is named after
# the repository; others (news-portal's article archives, the Antivirus tool released from C)
# are not GCenter packages. Own, non-archived repositories without such a release are marked
# "source": GCenter installs package projects among them from the source archive.
# The query is passed from a file so the quotes survive Windows PowerShell 5.1.
$query=New-TemporaryFile
try{
 Set-Content $query 'query {user(login:"Gorstaks"){repositories(first:100,privacy:PUBLIC){nodes{name isFork isArchived latestRelease{tagName releaseAssets(first:50){nodes{name}}}}}}}'
 $response=gh api graphql -F "query=@$query" | Out-String | ConvertFrom-Json
}finally{Remove-Item $query}
if(!$response.data.user.repositories.nodes){throw 'Cannot refresh release snapshot'}
$tags=[ordered]@{}
foreach($repo in $response.data.user.repositories.nodes | Sort-Object name){
 $own=@($repo.latestRelease.releaseAssets.nodes | Where-Object { $_ -and $_.name -and $_.name.StartsWith($repo.name,[StringComparison]::OrdinalIgnoreCase) })
 if($repo.latestRelease -and $own.Count -gt 0){$tags[$repo.name]=$repo.latestRelease.tagName}
 elseif(!$repo.isFork -and !$repo.isArchived){$tags[$repo.name]='source'}
}
$tags | ConvertTo-Json | Set-Content "$PSScriptRoot/../src/tags.json" -Encoding utf8
