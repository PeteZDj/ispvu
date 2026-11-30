$ErrorActionPreference = "Stop"
$agent = Join-Path $PSScriptRoot "agent\Ispvu.Agent.dll"
if (-not (Test-Path -LiteralPath $agent)) { throw "Bundled agent not found: $agent" }
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$action = New-ScheduledTaskAction -Execute $dotnet -Argument ('"' + $agent + '"') -WorkingDirectory (Split-Path $agent)
$trigger = New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)
Register-ScheduledTask -TaskName "ISPvu Monitor" -Action $action -Trigger $trigger -Settings $settings -Description "Private ISPvu internet performance monitor" -Force | Out-Null
Start-ScheduledTask -TaskName "ISPvu Monitor"

$desktop = Join-Path $PSScriptRoot "Ispvu.Desktop.exe"
if (Test-Path -LiteralPath $desktop) {
    $startup = [Environment]::GetFolderPath([Environment+SpecialFolder]::Startup)
    $shortcutPath = Join-Path $startup "ISPvu.lnk"
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $desktop
    $shortcut.Arguments = "--tray"
    $shortcut.WorkingDirectory = $PSScriptRoot
    $shortcut.IconLocation = "$desktop,0"
    $shortcut.Description = "ISPvu connection monitor"
    $shortcut.Save()
    Start-Process -FilePath $desktop -WorkingDirectory $PSScriptRoot
}

Write-Host "ISPvu Monitor and its tray controls will now start when $env:USERNAME signs in."
