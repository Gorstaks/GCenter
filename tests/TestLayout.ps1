$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot\..\src"
try {
 Add-Type -AssemblyName PresentationFramework
 $ui=[Windows.Markup.XamlReader]::Parse((Get-Content Main.xaml -Raw))
 $source=(Get-Content Center.cs -Raw)+(Get-Content SystemInfo.cs -Raw)+(Get-Content GitHub.cs -Raw)+(Get-Content Batch.cs -Raw)+(Get-Content Tray.cs -Raw)+(Get-Content Uninstall.cs -Raw)+(Get-Content Maintenance.cs -Raw)
 foreach($m in [regex]::Matches($source,'(?:Bind|Btn|Get<\w+>)\("(\w+)"')){
   if(!$ui.FindName($m.Groups[1].Value)){throw "Missing control $m"}
 }
 $repos=Get-Content seed.json -Raw | ConvertFrom-Json
 $ui.FindName('Projects').ItemsSource=@($repos | ForEach-Object {[pscustomobject]@{Title=$_.Name;Info='Applications   ·   v1.2.3'}})
 $ui.FindName('Groups').ItemsSource=@('All projects','Pinned','Quick actions','Installed','Updates','Deployment','Security','Networking','Applications','Utilities','Development','Other')
 $ui.FindName('Stats').Text='46 projects     /     42 releases     /     0 updates'
 $ui.FindName('Vitals').Text='CPU  100%      RAM  16.0 / 32.0 GB      E:\  512.0 GB free'
 $ui.FindName('Heading').Text='GSecurity-Ad-Shield'
 $ui.FindName('RunApp').Content='Update'
 $ui.FindName('Pin').Content='Unpin'
 $ui.FindName('Preview').Text='GitHub description'
 foreach($width in 840,1060){
   $ui.Content.Measure([Windows.Size]::new($width,600))
   $ui.Content.Arrange([Windows.Rect]::new(0,0,$width,600))
   Write-Host $width $ui.FindName('Projects').ActualWidth $ui.FindName('Preview').ActualHeight; if($ui.FindName('Projects').ActualWidth -lt 150 -or $ui.FindName('Preview').ActualHeight -lt 40){throw "Layout too small at $width"}
 }
 "$($repos.Count) repositories. Layout and control references passed."
} finally {Pop-Location}

if(!('ReleaseVersions' -as [type])){Add-Type -Path "$PSScriptRoot\..\src\ReleaseVersions.cs"}
foreach($case in @('1.0,1.0.0.0,Current','1.9,1.10,Update','2.1,2.0,Newer installed','unknown,1.0,Review','1.0,1.1-beta,Review','0.0.1,0.1.0,Update')){
 $a,$b,$expected=$case.Split(',')
 if([ReleaseVersions]::Decision($a,$b) -ne $expected){throw "Version check failed for $case"}
}
'Version checks passed.'



