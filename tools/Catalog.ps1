$ErrorActionPreference='Stop'
$rows=foreach($r in (Get-Content "$PSScriptRoot/../src/seed.json" -Raw | ConvertFrom-Json)){
 if($r.name -notmatch '^[a-z0-9_][a-z0-9_.-]*$'){continue}
 $url="https://github.com/Gorstaks/$($r.name)"
 "<article><a href='$url'>$($r.name)</a><p>$([Net.WebUtility]::HtmlEncode($r.description))</p><a href='$url/releases'>Releases and downloads &#8599;</a></article>"
}
(Get-Content "$PSScriptRoot/template.html" -Encoding UTF8 -Raw).Replace('CATALOG_ROWS',($rows -join [Environment]::NewLine)) | Set-Content "$PSScriptRoot/../Catalog.html" -Encoding utf8
