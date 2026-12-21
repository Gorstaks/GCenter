$ErrorActionPreference='Stop'
$response=gh api graphql -f query='query {user(login:"Gorstaks"){repositories(first:100,privacy:PUBLIC){nodes{name latestRelease{tagName}}}}}' | ConvertFrom-Json
if(!$response.data.user.repositories.nodes){throw 'Cannot refresh release snapshot'}
$tags=@{}
foreach($repo in $response.data.user.repositories.nodes){if($repo.latestRelease){$tags[$repo.name]=$repo.latestRelease.tagName}}
$tags | ConvertTo-Json | Set-Content "$PSScriptRoot/../src/tags.json" -Encoding utf8
