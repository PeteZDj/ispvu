param(
    [string]$Version = "0.1.0",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $root "artifacts\releases"
$staging = Join-Path $root "artifacts\staging"
New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
New-Item -ItemType Directory -Path $staging -Force | Out-Null

$targets = @(
    @{ Name = "win-x64"; Rid = "win-x64" },
    @{ Name = "macos-x64"; Rid = "osx-x64" },
    @{ Name = "macos-arm64"; Rid = "osx-arm64" },
    @{ Name = "linux-x64"; Rid = "linux-x64" }
)

dotnet test (Join-Path $root "ISPvu.slnx") -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "tests failed with exit code $LASTEXITCODE" }

foreach ($target in $targets) {
    $packageRoot = Join-Path $staging ("ispvu-" + $target.Name)
    $agentRoot = Join-Path $packageRoot "agent"
    New-Item -ItemType Directory -Path $packageRoot -Force | Out-Null
    New-Item -ItemType Directory -Path $agentRoot -Force | Out-Null

    dotnet publish (Join-Path $root "src\Ispvu.Desktop\Ispvu.Desktop.csproj") -c $Configuration -r $target.Rid --self-contained false -p:Version=$Version -o $packageRoot
    if ($LASTEXITCODE -ne 0) { throw "desktop publish failed for $($target.Rid)" }
    dotnet publish (Join-Path $root "src\Ispvu.Agent\Ispvu.Agent.csproj") -c $Configuration -r $target.Rid --self-contained false -p:Version=$Version -o $agentRoot
    if ($LASTEXITCODE -ne 0) { throw "agent publish failed for $($target.Rid)" }

    Copy-Item (Join-Path $root "deploy\package\README.txt") (Join-Path $packageRoot "README.txt") -Force
    if ($target.Name -eq "win-x64") {
        Copy-Item (Join-Path $root "deploy\windows\install-monitor.ps1") $packageRoot -Force
        Copy-Item (Join-Path $root "deploy\windows\uninstall-monitor.ps1") $packageRoot -Force
    } elseif ($target.Name -like "macos-*") {
        Copy-Item (Join-Path $root "deploy\macos\install-monitor.sh") $packageRoot -Force
    } else {
        Copy-Item (Join-Path $root "deploy\linux\install-monitor.sh") $packageRoot -Force
    }

    $zip = Join-Path $artifacts ("ispvu-" + $target.Name + ".zip")
    Compress-Archive -Path (Join-Path $packageRoot "*") -DestinationPath $zip -Force
    Get-FileHash $zip -Algorithm SHA256 | ForEach-Object { "$($_.Hash.ToLower())  $(Split-Path $zip -Leaf)" } | Set-Content "$zip.sha256"
}

Get-ChildItem $artifacts -File | Select-Object Name, Length
