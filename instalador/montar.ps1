# Monta a Celestia Bar a partir do codigo desta pasta: instalador, versao portatil e somas de verificacao.
# So usa o compilador que ja vem com o Windows. Uso: powershell -File instalador\montar.ps1
param([string]$Saida = 'saida')
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot; $net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $fora = Join-Path $raiz $Saida; $prog = Join-Path $fora 'programa'; $obra = Join-Path $fora 'obra'
if (Test-Path $fora) { Remove-Item $fora -Recurse -Force }
New-Item -ItemType Directory $prog, $obra | Out-Null
$versao = [regex]::Match([IO.File]::ReadAllText("$raiz\codigo\Barra.cs"), 'AssemblyVersion\("([\d.]+)"\)').Groups[1].Value; $curta = ($versao -split '\.')[0..1] -join '.'

function Compilar($pasta, [string[]]$resto) {
    Push-Location $pasta
    try { & "$net\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 '/nowarn:1701,1702,169' "/lib:$net\WPF" /r:System.dll /r:System.Core.dll /r:System.Xaml.dll /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll @resto; if ($LASTEXITCODE) { throw "A compilacao falhou em $pasta" } } finally { Pop-Location }
}
function Zipar($de, $para) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $z = [IO.Compression.ZipFile]::Open($para, 'Create')
    try { Get-ChildItem $de -Recurse -File | Sort-Object FullName | ForEach-Object { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, $_.FullName.Substring($de.Length + 1).Replace('\', '/'), 'Optimal') } } finally { $z.Dispose() }
}

foreach ($n in 'codigo', 'ferramentas', 'fontes', 'recursos', 'CelestiaBar.exe.config', 'LICENSE') { Copy-Item "$raiz\$n" $prog -Recurse }
Compilar $prog @('/win32icon:recursos\icone.ico', '/win32manifest:recursos\programa.manifest', '/out:CelestiaBar.exe', '/r:System.Xml.dll', '/r:System.Runtime.Serialization.dll', 'codigo\*.cs')
Zipar $prog "$fora\CelestiaBar-$curta-portatil.zip"

Copy-Item "$PSScriptRoot\logo.png", "$PSScriptRoot\capa.jpg", "$raiz\recursos\icone.ico", "$raiz\recursos\programa.manifest" $obra
[IO.File]::WriteAllText("$obra\Instalador.cs", ([IO.File]::ReadAllText("$PSScriptRoot\Instalador.cs") -replace 'Version\("[\d.]+"\)', "Version(`"$versao`")"), (New-Object Text.UTF8Encoding $false))
$comum = '/win32icon:icone.ico', '/win32manifest:programa.manifest', '/r:UIAutomationTypes.dll', '/res:logo.png', '/res:capa.jpg'
Compilar $obra ($comum + '/define:DESINSTALAR' + "/out:$prog\Desinstalar.exe" + 'Instalador.cs')
Zipar $prog "$obra\pacote.zip"
Compilar $obra ($comum + '/r:System.IO.Compression.dll' + '/res:pacote.zip' + "/out:$fora\CelestiaBar-Instalador.exe" + 'Instalador.cs')

$somas = Get-ChildItem $fora -File | Sort-Object Name | ForEach-Object { (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower() + '  ' + $_.Name }
[IO.File]::WriteAllText("$fora\SHA256SUMS.txt", ($somas -join "`n") + "`n")
Remove-Item $obra, $prog -Recurse -Force
"Celestia Bar $curta"; $somas
