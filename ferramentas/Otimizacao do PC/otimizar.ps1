# Ajustes do Windows para a interface continuar rápida com o PC no limite.
# Tudo o que muda é anotado em copia.json, e o botão "Desfazer a otimização", em Configurações > Desempenho, devolve como estava.
param([switch]$Desfazer)
$ErrorActionPreference = 'Stop'
$aqui = Split-Path -Parent $MyInvocation.MyCommand.Path
$copia = Join-Path $aqui 'copia.json'
$ifeo = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options'
$prio = 'HKLM:\SYSTEM\CurrentControlSet\Control\PriorityControl'
$alto = '8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c'

function Fim { Write-Host ''; Read-Host '  Enter para fechar' | Out-Null; exit }
function Diga($t) { Write-Host "  $t" }
function Passo($nome, [scriptblock]$fazer) {
    Write-Host ""; Write-Host $nome -ForegroundColor Cyan
    try { & $fazer } catch { Write-Host "  Não deu certo: $($_.Exception.Message)" -ForegroundColor Yellow }
}
function PlanoAtual { if ((powercfg /getactivescheme | Out-String) -match '([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})') { $Matches[1] } else { '' } }
function Valor($chave, $nome) { $p = Get-ItemProperty -Path $chave -Name $nome -ErrorAction SilentlyContinue; if ($null -eq $p) { $null } else { $p.$nome } }

# nome do programa; processador (3 alta, 5 abaixo do normal); disco (3 alta, 1 baixa). Acrescente aqui os seus
$programas = @(
    @{ Nome = 'CelestiaBar.exe'; Cpu = 3; Disco = 3 }
)

if ($Desfazer) {
    if (-not (Test-Path $copia)) { Diga 'Não há nada para desfazer.'; Fim }
    $c = Get-Content $copia -Raw -Encoding UTF8 | ConvertFrom-Json
    Passo 'Prioridade dos programas' {
        foreach ($p in $c.Programas) {
            $k = Join-Path $ifeo (Join-Path $p.Nome 'PerfOptions')
            foreach ($v in $p.Valores) { if ($null -eq $v.Era) { Remove-ItemProperty -Path $k -Name $v.Nome -ErrorAction SilentlyContinue } else { Set-ItemProperty -Path $k -Name $v.Nome -Value ([int]$v.Era) -Type DWord } }
            if (-not $p.Existia -and (Test-Path $k)) { Remove-Item $k -Force; $pai = Join-Path $ifeo $p.Nome; $r = Get-Item $pai; if ($r.ValueCount -eq 0 -and $r.SubKeyCount -eq 0) { Remove-Item $pai -Force } }
        }
        Diga 'Voltou ao que era.'
    }
    Passo 'Plano de energia' { if ($c.Plano) { powercfg /setactive $c.Plano; Diga 'Voltou ao que era.' } else { Diga 'Não tinha sido mudado.' } }
    Passo 'Memória virtual' { if ($c.PaginaMudou) { Get-CimInstance Win32_ComputerSystem | Set-CimInstance -Property @{ AutomaticManagedPagefile = $false }; foreach ($a in $c.Paginas) { $e = Get-CimInstance Win32_PageFileSetting | Where-Object { $_.Name -eq $a.Nome }; $v = @{ InitialSize = [uint32]$a.Min; MaximumSize = [uint32]$a.Max }; if ($e) { $e | Set-CimInstance -Property $v } else { $v.Name = $a.Nome; New-CimInstance -ClassName Win32_PageFileSetting -Property $v | Out-Null } }; Diga 'Voltou ao que era. Vale depois de reiniciar.' } else { Diga 'Não tinha sido mudada.' } }
    Passo 'Compressão da memória' { if ($c.CompressaoMudou) { Disable-MMAgent -MemoryCompression; Diga 'Voltou ao que era. Vale depois de reiniciar.' } else { Diga 'Não tinha sido mudada.' } }
    Passo 'Prioridade da janela em uso' { if ($c.SeparacaoMudou) { Set-ItemProperty -Path $prio -Name Win32PrioritySeparation -Value ([int]$c.Separacao) -Type DWord; Diga 'Voltou ao que era.' } else { Diga 'Não tinha sido mudada.' } }
    Move-Item $copia (Join-Path $aqui ('copia-desfeita-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.json'))
    Write-Host ''; Write-Host 'Pronto. Reinicie o PC para tudo voltar.' -ForegroundColor Green; Fim
}

if (Test-Path $copia) { Write-Host 'O PC já foi otimizado. Para refazer, use antes o "Desfazer a otimização".' -ForegroundColor Yellow; Fim }
$c = [ordered]@{ Quando = (Get-Date).ToString('s'); Programas = @(); Plano = ''; PaginaMudou = $false; Paginas = @(); CompressaoMudou = $false; SeparacaoMudou = $false; Separacao = $null }
# grava a cada passo: se algo parar no meio, o que já mudou pode ser desfeito
function Gravar { $script:c | ConvertTo-Json -Depth 6 | Set-Content -Path $copia -Encoding UTF8 }

Passo '1. Prioridade no processador e no disco' {
    foreach ($p in $programas) {
        $k = Join-Path $ifeo (Join-Path $p.Nome 'PerfOptions'); $existia = Test-Path $k
        $script:c.Programas += @{ Nome = $p.Nome; Existia = $existia; Valores = @(@{ Nome = 'CpuPriorityClass'; Era = (Valor $k 'CpuPriorityClass') }, @{ Nome = 'IoPriority'; Era = (Valor $k 'IoPriority') }) }; Gravar
        if (-not $existia) { New-Item -Path $k -Force | Out-Null }
        Set-ItemProperty -Path $k -Name CpuPriorityClass -Value $p.Cpu -Type DWord; Set-ItemProperty -Path $k -Name IoPriority -Value $p.Disco -Type DWord
    }
    Diga 'A barra passa na frente dos outros programas.'
}
Passo '2. Memória virtual (evita travar quando a RAM enche)' {
    $s = Get-CimInstance Win32_ComputerSystem
    if ($s.AutomaticManagedPagefile) { Diga 'Já está no automático.' }
    else {
        $script:c.Paginas = @(Get-CimInstance Win32_PageFileSetting | ForEach-Object { @{ Nome = $_.Name; Min = $_.InitialSize; Max = $_.MaximumSize } }); $script:c.PaginaMudou = $true; Gravar
        $s | Set-CimInstance -Property @{ AutomaticManagedPagefile = $true }; Diga 'Estava fixa ou desligada. Agora o Windows cuida do tamanho (vale depois de reiniciar).'
    }
    $d = Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='$env:SystemDrive'"; $livre = [math]::Round($d.FreeSpace / 1GB)
    if ($livre -lt 25) { Write-Host "  Atenção: só há $livre GB livres em $env:SystemDrive. Com pouco espaço, a memória virtual não consegue crescer." -ForegroundColor Yellow }
}
Passo '3. Compressão da memória' {
    if ((Get-MMAgent).MemoryCompression) { Diga 'Já está ligada.' } else { Enable-MMAgent -MemoryCompression; $script:c.CompressaoMudou = $true; Gravar; Diga 'Ligada: cabe mais coisa na RAM antes de usar o disco (vale depois de reiniciar).' }
}
Passo '4. Plano de energia' {
    if (Get-CimInstance Win32_Battery) { Diga 'É um notebook, então deixei como está para poupar a bateria.' }
    else {
        $era = PlanoAtual
        if ($era -eq $alto -or $era -eq 'e9a42b02-d5df-448d-aa00-03f14749eb61') { Diga 'Já está no alto desempenho.' }
        elseif ((powercfg /list | Out-String) -notmatch $alto) { Diga 'Este Windows não tem o plano de alto desempenho. Deixei como está.' }
        else { $script:c.Plano = $era; Gravar; powercfg /setactive $alto; if ((PlanoAtual) -eq $alto) { Diga 'Alto desempenho: o processador responde na hora, com um consumo um pouco maior.' } else { Diga 'O Windows não aceitou a troca.' } }
    }
}
Passo '5. Prioridade da janela em uso' {
    $v = Valor $prio 'Win32PrioritySeparation'
    if ($v -eq 2 -or $v -eq 38) { Diga 'Já está no melhor valor.' } else { $script:c.Separacao = $v; $script:c.SeparacaoMudou = $true; Gravar; Set-ItemProperty -Path $prio -Name Win32PrioritySeparation -Value 38 -Type DWord; Diga "Estava em $v, um valor que tira a vez da janela em uso. Corrigido." }
}
Gravar
Write-Host ''; Write-Host 'Pronto. Reinicie o PC para tudo valer.' -ForegroundColor Green
Write-Host 'Para voltar atrás, use "Desfazer a otimização" em Configurações > Desempenho.'
Fim
