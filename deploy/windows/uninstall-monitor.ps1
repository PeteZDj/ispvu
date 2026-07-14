$task = Get-ScheduledTask -TaskName "ISPvu Monitor" -ErrorAction SilentlyContinue
if ($task) { Unregister-ScheduledTask -TaskName "ISPvu Monitor" -Confirm:$false }
Get-Process Ispvu.Agent -ErrorAction SilentlyContinue | Stop-Process
Write-Host "ISPvu Monitor startup task removed. Local measurement data was preserved."

