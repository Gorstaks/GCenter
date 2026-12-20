$ErrorActionPreference='Stop'
$dest=Join-Path $env:LOCALAPPDATA 'Programs\GCenter'
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item "$PSScriptRoot\GCenter.exe" $dest
