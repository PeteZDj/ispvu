param(
    [string]$Output = "",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($Output)) { $Output = Join-Path $root "artifacts\iis" }
$Output = [System.IO.Path]::GetFullPath($Output)
New-Item -ItemType Directory -Path $Output -Force | Out-Null

Push-Location (Join-Path $root "web")
try {
    npm ci
    if ($LASTEXITCODE -ne 0) { throw "npm ci failed with exit code $LASTEXITCODE" }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw "web build failed with exit code $LASTEXITCODE" }
} finally {
    Pop-Location
}

dotnet test (Join-Path $root "ISPvu.slnx") -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "tests failed with exit code $LASTEXITCODE" }
dotnet publish (Join-Path $root "src\Ispvu.Api\Ispvu.Api.csproj") -c $Configuration -o $Output
if ($LASTEXITCODE -ne 0) { throw "IIS publish failed with exit code $LASTEXITCODE" }
Copy-Item (Join-Path $root "deploy\iis\web.config") (Join-Path $Output "web.config") -Force

Write-Host "ISPvu IIS package created at $Output"
