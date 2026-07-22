<#
    Fase 1 - Ambiente (Chocolatey + PowerShell)
    Prepara a maquina local para o projeto: Chocolatey, Docker Desktop, .NET SDK,
    Git e a ferramenta dotnet-ef. Idempotente - pode ser rodado varias vezes.

    Requer PowerShell elevado (Executar como Administrador) por causa da instalacao
    do Docker Desktop e dos pacotes via Chocolatey.
#>

$ErrorActionPreference = 'Stop'

function Refresh-Path {
    $env:Path = [System.Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' +
                [System.Environment]::GetEnvironmentVariable('Path', 'User')
}

# 1. Chocolatey
if (-not (Get-Command choco -ErrorAction SilentlyContinue)) {
    Write-Host "Instalando Chocolatey..."
    Set-ExecutionPolicy Bypass -Scope Process -Force
    [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.ServicePointManager]::SecurityProtocol -bor 3072
    Invoke-Expression ((New-Object System.Net.WebClient).DownloadString('https://community.chocolatey.org/install.ps1'))
    Refresh-Path
} else {
    Write-Host "Chocolatey ja instalado: $(choco --version)"
}

# 2. Pacotes necessarios
$pacotes = @('docker-desktop', 'dotnet-sdk', 'git')
foreach ($pacote in $pacotes) {
    Write-Host "Instalando/validando pacote: $pacote"
    choco install $pacote -y --no-progress
}
Refresh-Path

# 3. Ferramenta dotnet-ef (global tool)
$efInstalado = dotnet tool list --global | Select-String 'dotnet-ef'
if (-not $efInstalado) {
    Write-Host "Instalando dotnet-ef..."
    dotnet tool install --global dotnet-ef
} else {
    Write-Host "dotnet-ef ja instalado."
}

# 4. Subir o Docker Desktop e aguardar o engine responder
$dockerExe = "C:\Program Files\Docker\Docker\Docker Desktop.exe"
$engineOk = $false
docker info *> $null
if ($LASTEXITCODE -eq 0) {
    $engineOk = $true
    Write-Host "Docker engine ja estava rodando."
} elseif (Test-Path $dockerExe) {
    Write-Host "Iniciando Docker Desktop..."
    Start-Process $dockerExe
    $deadline = (Get-Date).AddMinutes(5)
    do {
        Start-Sleep -Seconds 5
        docker info *> $null
    } until ($LASTEXITCODE -eq 0 -or (Get-Date) -gt $deadline)
    $engineOk = ($LASTEXITCODE -eq 0)
} else {
    throw "Docker Desktop nao encontrado em '$dockerExe' apos a instalacao."
}

if (-not $engineOk) {
    throw "Docker engine nao respondeu apos 5 minutos. Verifique se o Docker Desktop pediu reinicializacao do Windows."
}

# 5. Smoke test
Write-Host "Rodando smoke test (hello-world)..."
docker run --rm hello-world | Out-Null
Write-Host "Ambiente pronto: Chocolatey, Docker, .NET SDK, Git e dotnet-ef OK."
