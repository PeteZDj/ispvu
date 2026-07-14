$ErrorActionPreference = "Stop"
$agent = Join-Path $PSScriptRoot "agent\Ispvu.Agent.dll"
if (-not (Test-Path -LiteralPath $agent)) { throw "Bundled agent not found: $agent" }
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$action = New-ScheduledTaskAction -Execute $dotnet -Argument ('"' + $agent + '"') -WorkingDirectory (Split-Path $agent)
$trigger = New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)
Register-ScheduledTask -TaskName "ISPvu Monitor" -Action $action -Trigger $trigger -Settings $settings -Description "Private ISPvu internet performance monitor" -Force | Out-Null
Start-ScheduledTask -TaskName "ISPvu Monitor"
Write-Host "ISPvu Monitor will now start when $env:USERNAME signs in."

