param([string]$Rid='win-x64',[string]$Version='0.3.1',[string]$Vpk='vpk')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$stage=Join-Path $root "artifacts/updates-$Rid-$Version"
$out=Join-Path $root "artifacts/feed-$Rid"
$desktop=Join-Path $root 'src/Ispvu.Desktop/Ispvu.Desktop.csproj'
$agent=Join-Path $root 'src/Ispvu.Agent/Ispvu.Agent.csproj'
dotnet publish $desktop -c Release -r $Rid --self-contained true -p:Version=$Version -o $stage
if($LASTEXITCODE){throw 'Desktop publish failed'}
dotnet publish $agent -c Release -r $Rid --self-contained true -p:Version=$Version -o (Join-Path $stage 'agent')
if($LASTEXITCODE){throw 'Monitor publish failed'}
$exe=if($Rid.StartsWith('win')){'Ispvu.Desktop.exe'}else{'Ispvu.Desktop'}
& $Vpk pack --packId ISPvu --packTitle ISPvu --packVersion $Version --packDir $stage --mainExe $exe --runtime $Rid --channel $Rid --outputDir $out
if($LASTEXITCODE){throw 'Installer packaging failed'}
