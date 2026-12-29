# Põe a tela de login da barra no lugar da tela do Windows ao ligar o PC, e desfaz.
# A senha nunca passa por aqui: quem a recebe e guarda é a janela "Contas de Usuário" do próprio Windows.
param([switch]$Tirar, [string]$Exe, [string]$Usuario)
$ErrorActionPreference = 'Stop'
$aqui = Split-Path -Parent $MyInvocation.MyCommand.Path
$copia = Join-Path $aqui 'copia.json'
$tarefa = 'BarraLateralLogin'
$logon = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon'
$semSenha = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\PasswordLess\Device'
$regras = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System'
$boas = 'HKLM:\SOFTWARE\Microsoft\Windows Embedded\EmbeddedLogon'
$recurso = 'Client-EmbeddedLogon'   # tirar a tela "Bem-vindo": a Microsoft só permite nas edições Enterprise, Education e IoT
$trava = '0e796bdb-100d-47d6-a2d5-f7d2daa51f51'   # pedir senha ao acordar

function Diga($t, $cor = 'Gray') { Write-Host "  $t" -ForegroundColor $cor }
function Valor($chave, $nome) { $p = Get-ItemProperty -Path $chave -Name $nome -ErrorAction SilentlyContinue; if ($null -eq $p) { $null } else { $p.$nome } }
function Gravar($chave, $nome, $valor, $tipo) { if (-not (Test-Path $chave)) { New-Item -Path $chave -Force | Out-Null }; Set-ItemProperty -Path $chave -Name $nome -Value $valor -Type $tipo }
function Devolver($chave, $nome, $era, $tipo) { if ($null -eq $era) { Remove-ItemProperty -Path $chave -Name $nome -ErrorAction SilentlyContinue } else { Gravar $chave $nome $era $tipo } }
# O Windows guarda o plano de energia em dois valores: na tomada e na bateria
function PedeAoAcordar {
    $r = @(powercfg /qh SCHEME_CURRENT SUB_NONE $trava | Out-String | Select-String -Pattern '0x([0-9a-fA-F]{8})' -AllMatches | ForEach-Object { $_.Matches } | ForEach-Object { [Convert]::ToInt32($_.Groups[1].Value, 16) })
    if ($r.Count -ge 2) { @($r[-2], $r[-1]) } else { @() }
}
function PorAoAcordar($ac, $dc) {
    powercfg /setacvalueindex SCHEME_CURRENT SUB_NONE $trava $ac | Out-Null
    powercfg /setdcvalueindex SCHEME_CURRENT SUB_NONE $trava $dc | Out-Null
    powercfg /setactive SCHEME_CURRENT | Out-Null
}
function RecursoLigado { (dism /online /english /get-featureinfo /featurename:$recurso | Out-String) -match 'State : Enable' }
# Apaga a senha que o Windows guardou para entrar sozinho
function EsquecerSenha {
    if (-not ('BarraLsa' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class BarraLsa {
    [StructLayout(LayoutKind.Sequential)] struct TEXTO { public ushort Tam, Max; public IntPtr P; }
    [StructLayout(LayoutKind.Sequential)] struct OBJ { public int Tam; public IntPtr Raiz, Nome; public uint Atr; public IntPtr Seg, Qos; }
    [DllImport("advapi32.dll")] static extern uint LsaOpenPolicy(IntPtr pc, ref OBJ o, uint acesso, out IntPtr h);
    [DllImport("advapi32.dll")] static extern uint LsaStorePrivateData(IntPtr h, ref TEXTO chave, IntPtr dado);
    [DllImport("advapi32.dll")] static extern uint LsaClose(IntPtr h);
    public static uint Apagar(string nome) {
        OBJ o = new OBJ(); o.Tam = Marshal.SizeOf(typeof(OBJ)); IntPtr h; uint r = LsaOpenPolicy(IntPtr.Zero, ref o, 0x20, out h); if (r != 0) return r;
        TEXTO t = new TEXTO(); t.P = Marshal.StringToHGlobalUni(nome); t.Tam = (ushort)(nome.Length * 2); t.Max = (ushort)(t.Tam + 2);
        try { return LsaStorePrivateData(h, ref t, IntPtr.Zero); } finally { Marshal.FreeHGlobal(t.P); LsaClose(h); }
    }
}
'@
    }
    $r = [BarraLsa]::Apagar('DefaultPassword')
    if ($r -ne 0 -and $r -ne 3221225524) { throw ('erro 0x{0:X8}' -f $r) }
    Remove-ItemProperty -Path $logon -Name DefaultPassword -ErrorAction SilentlyContinue
}

$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) {
    $a = "-NoProfile -ExecutionPolicy Bypass -File `"$($MyInvocation.MyCommand.Path)`" -Usuario `"$Usuario`""
    if ($Tirar) { $a += ' -Tirar' } else { $a += " -Exe `"$Exe`"" }
    try { $p = Start-Process "$PSHOME\powershell.exe" -Verb RunAs -Wait -PassThru -ArgumentList $a } catch { exit 1 }
    exit $p.ExitCode
}

if ($Tirar) {
    $Host.UI.RawUI.WindowTitle = 'Voltar para a tela do Windows'
    $c = if (Test-Path $copia) { Get-Content $copia -Raw -Encoding UTF8 | ConvertFrom-Json } else { $null }
    $falhou = $false
    # O principal vem primeiro: a partir daqui o Windows volta a pedir a senha, aconteça o que acontecer depois
    try { Gravar $logon 'AutoAdminLogon' '0' 'String'; Diga 'O Windows volta a pedir a senha ao ligar.' 'Green' } catch { $falhou = $true; Diga "Não deu certo: $($_.Exception.Message)" 'Yellow' }
    try { EsquecerSenha; Diga 'A senha guardada pelo Windows foi apagada.' 'Green' } catch { $falhou = $true; Diga "Não consegui apagar a senha guardada: $($_.Exception.Message)" 'Yellow' }
    try { if ($c -and $c.Acordar.Count -eq 2) { PorAoAcordar $c.Acordar[0] $c.Acordar[1] } else { PorAoAcordar 1 1 }; Diga 'Senha ao acordar: como era antes.' 'Green' } catch { $falhou = $true; Diga "Energia: $($_.Exception.Message)" 'Yellow' }
    try { if ($c) { Devolver $semSenha 'DevicePasswordLessBuildVersion' $c.SemSenha 'DWord'; Devolver $regras 'DisableAutomaticRestartSignOn' $c.Reinicio 'DWord' } } catch { $falhou = $true; Diga "Registro: $($_.Exception.Message)" 'Yellow' }
    try { if ($c -and $c.BoasVindas) { Devolver $boas 'HideAutoLogonUI' $c.BoasVindas.Era 'DWord'; if (-not $c.BoasVindas.Ligado) { dism /online /disable-feature /featurename:$recurso /norestart | Out-Null }; Diga 'A tela "Bem-vindo" do Windows volta.' 'Green' } } catch { $falhou = $true; Diga "Bem-vindo: $($_.Exception.Message)" 'Yellow' }
    Unregister-ScheduledTask -TaskName $tarefa -Confirm:$false -ErrorAction SilentlyContinue
    if (-not $falhou) { Remove-Item $copia -ErrorAction SilentlyContinue }
    Write-Host ''; Read-Host '  Enter para fechar' | Out-Null
    exit $(if ($falhou) { 3 } else { 0 })
}

$Host.UI.RawUI.WindowTitle = 'Tela de login da barra ao ligar o PC'
Write-Host ''
Write-Host '  Tela de login da barra no lugar da tela do Windows' -ForegroundColor Cyan
Write-Host ''
Diga 'O que muda ao ligar, reiniciar ou acordar o PC:'
Diga ' - o Windows entra sozinho na sua conta e quem pede a senha é a tela da barra;'
Diga ' - sua senha fica guardada, cifrada, pelo próprio Windows. Quem for administrador deste PC consegue lê-la.'
Write-Host ''
Diga 'Isto protege menos que a tela do Windows. Serve para um PC de casa, não para um que outras pessoas possam mexer.' 'Yellow'
Write-Host ''
if ((Read-Host '  Continuar? (S/N)') -notmatch '^[sS]') { Diga 'Nada foi mudado.'; exit 2 }

try {
    if (-not (Test-Path $copia)) {
        @{ SemSenha = (Valor $semSenha 'DevicePasswordLessBuildVersion'); Reinicio = (Valor $regras 'DisableAutomaticRestartSignOn'); Acordar = @(PedeAoAcordar) } | ConvertTo-Json | Set-Content $copia -Encoding UTF8
    }
    if ((Valor $logon 'AutoAdminLogon') -ne '1') {
        Gravar $semSenha 'DevicePasswordLessBuildVersion' 0 'DWord'   # sem isto o Windows esconde a caixinha
        do {
            Write-Host ''
            Diga 'Vai abrir a janela "Contas de Usuário" do Windows. Nela:' 'Cyan'
            Diga "  1. clique no seu nome ($(($Usuario -split '\\')[-1])) na lista;"
            Diga '  2. DESMARQUE "Os usuários devem digitar um nome de usuário e uma senha para usar este computador";'
            Diga '  3. clique em OK e digite a senha da conta duas vezes. É a senha, não o PIN. Se a conta não tem senha, deixe vazio.'
            Read-Host '  Enter para abrir' | Out-Null
            Start-Process "$env:SystemRoot\System32\netplwiz.exe" -Wait
            $ok = (Valor $logon 'AutoAdminLogon') -eq '1'
            if (-not $ok) { Read-Host '  Se a janela ainda está aberta, termine nela. Depois aperte Enter' | Out-Null; $ok = (Valor $logon 'AutoAdminLogon') -eq '1' }
            if (-not $ok) { Write-Host ''; Diga 'A caixinha continua marcada.' 'Yellow'; if ((Read-Host '  Tentar de novo? (S/N)') -notmatch '^[sS]') { break } }
        } while (-not $ok)
        if (-not $ok) { Devolver $semSenha 'DevicePasswordLessBuildVersion' (Get-Content $copia -Raw -Encoding UTF8 | ConvertFrom-Json).SemSenha 'DWord'; Remove-Item $copia -ErrorAction SilentlyContinue; Diga 'Nada foi mudado.'; Read-Host '  Enter para fechar' | Out-Null; exit 2 }
    }
    $quem = Valor $logon 'DefaultUserName'
    if ($quem -and ($quem -split '\\')[-1] -ne ($Usuario -split '\\')[-1]) { Diga "Atenção: o Windows vai entrar na conta $quem, e a tela da barra só aparece na conta $Usuario." 'Yellow' }
    Diga 'Entrada automática ligada.' 'Green'
}
catch { Diga "Não deu certo: $($_.Exception.Message)" 'Yellow'; Read-Host '  Enter para fechar' | Out-Null; exit 1 }

# A barra começa junto com a conta, sem a espera que o Windows dá aos outros programas
try {
    $acao = New-ScheduledTaskAction -Execute $Exe -Argument '/inicio'
    $quando = New-ScheduledTaskTrigger -AtLogOn -User $Usuario
    $dono = New-ScheduledTaskPrincipal -UserId $Usuario -LogonType Interactive -RunLevel Limited
    $como = New-ScheduledTaskSettingsSet -Priority 4 -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)
    Register-ScheduledTask -TaskName $tarefa -Action $acao -Trigger $quando -Principal $dono -Settings $como -Force | Out-Null
    Diga 'A barra abre no primeiro instante da entrada.' 'Green'
} catch {
    # Sem a tarefa, a área de trabalho ficaria aberta por vários segundos: melhor não deixar pela metade
    Diga "Não consegui criar a tarefa de início: $($_.Exception.Message)" 'Yellow'
    try { Gravar $logon 'AutoAdminLogon' '0' 'String'; EsquecerSenha } catch { Diga "E a entrada automática continua ligada: $($_.Exception.Message)" 'Red' }
    Diga 'Desliguei a entrada automática. A tela do Windows continua como era.'; Read-Host '  Enter para fechar' | Out-Null; exit 1
}
try { PorAoAcordar 0 0; Diga 'Ao acordar da suspensão, quem pede a senha também é a tela da barra.' 'Green' } catch { Diga "Energia: $($_.Exception.Message)" 'Yellow' }
try { Gravar $regras 'DisableAutomaticRestartSignOn' 1 'DWord' } catch { Diga "Registro: $($_.Exception.Message)" 'Yellow' }  # senão, depois de uma atualização o Windows tranca com a tela dele
try {
    if ((Valor 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' 'EditionID') -match '^(Enterprise|Education|IoTEnterprise)') {
        $c = Get-Content $copia -Raw -Encoding UTF8 | ConvertFrom-Json
        if (-not $c.BoasVindas) { $c | Add-Member -Force -NotePropertyName BoasVindas -NotePropertyValue ([pscustomobject]@{ Era = (Valor $boas 'HideAutoLogonUI'); Ligado = [bool](RecursoLigado) }); $c | ConvertTo-Json | Set-Content $copia -Encoding UTF8 }
        if (-not (RecursoLigado)) { Diga 'Ligando o recurso do Windows que tira a tela "Bem-vindo" (pode levar um minuto)...'; dism /online /enable-feature /featurename:$recurso /norestart | Out-Null }
        if (RecursoLigado) { Gravar $boas 'HideAutoLogonUI' 1 'DWord'; Diga 'A tela "Bem-vindo" do Windows não aparece mais.' 'Green' } else { Diga 'O Windows não aceitou tirar a tela "Bem-vindo".' 'Yellow' }
    } else { Diga 'A tela "Bem-vindo" ainda aparece por um instante: esta edição do Windows não deixa tirar.' }
} catch { Diga "Bem-vindo: $($_.Exception.Message)" 'Yellow' }
Write-Host ''
Diga 'Pronto. Reinicie o PC para ver.' 'Cyan'
Read-Host '  Enter para fechar' | Out-Null
exit 0
