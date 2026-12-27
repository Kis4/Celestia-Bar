# Liga ou desliga o inicio imediato da barra nova (tarefa do Windows "BarraLateral").
param([string]$Exe, [string]$Usuario, [switch]$Tirar)
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) {
    $a = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$($MyInvocation.MyCommand.Path)`""
    if ($Tirar) { $a += ' -Tirar' } else { $a += " -Exe `"$Exe`" -Usuario `"$Usuario`"" }
    try { Start-Process powershell -Verb RunAs -WindowStyle Hidden -Wait -ArgumentList $a } catch { exit 1 }
    exit
}
if ($Tirar) { Unregister-ScheduledTask -TaskName BarraLateral -Confirm:$false -ErrorAction SilentlyContinue; exit }
$acao = New-ScheduledTaskAction -Execute $Exe -Argument '/inicio'
$quando = New-ScheduledTaskTrigger -AtLogOn -User $Usuario
$quem = New-ScheduledTaskPrincipal -UserId $Usuario -LogonType Interactive -RunLevel Limited
$como = New-ScheduledTaskSettingsSet -Priority 4 -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)
Register-ScheduledTask -TaskName BarraLateral -Action $acao -Trigger $quando -Principal $quem -Settings $como -Force | Out-Null
