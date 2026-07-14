$task = Get-ScheduledTask -TaskName "ISPvu Monitor" -ErrorAction SilentlyContinue
if ($task) { Unregister-ScheduledTask -TaskName "ISPvu Monitor" -Confirm:$false }
Get-Process Ispvu.Agent -ErrorAction SilentlyContinue | Stop-Process
$shortcut = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::Startup)) "ISPvu.lnk"
Remove-Item -LiteralPath $shortcut -Force -ErrorAction SilentlyContinue
Write-Host "ISPvu Monitor startup entries were removed. Local measurement data was preserved."
