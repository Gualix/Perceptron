param(
    [switch]$DetectOnly,
    [switch]$BuildOnly,
    [switch]$SkipBuild,
    [switch]$Development
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$UnityExe = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
$AdbExe = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
$ApkPath = Join-Path $ProjectRoot "Builds\Perceptron.apk"
$BuildLog = Join-Path $ProjectRoot "Logs\quest2-build.log"
$PackageId = "com.perceptron.vr"
$Activity = "com.unity3d.player.UnityPlayerGameActivity"

Write-Host "=== PERCEPTRON :: Meta Quest 2 Automation ==="
Write-Host "Unity 6000.3.29f1 | Package: $PackageId"

function Get-QuestDevice {
    $prev = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    $lines = & $AdbExe devices -l 2>&1
    $ErrorActionPreference = $prev
    foreach ($line in $lines) {
        if ("$line" -match "^(\S+)\s+device\b") {
            return $Matches[1]
        }
    }
    return $null
}

if ($DetectOnly) {
    $serial = Get-QuestDevice
    if (-not $serial) { Write-Error "No se detectó ningún Meta Quest por ADB."; exit 1 }
    $model = (& $AdbExe -s $serial shell getprop ro.product.model).Trim()
    $android = (& $AdbExe -s $serial shell getprop ro.build.version.release).Trim()
    Write-Host "[OK] Dispositivo: $serial ($model, Android $android)"
    exit 0
}

if (-not $SkipBuild) {
    if ((Get-Process -Name Unity -ErrorAction SilentlyContinue)) {
        Write-Error "Unity Editor está abierto. Ciérralo antes de compilar en modo headless."
        exit 1
    }
    if (Test-Path (Join-Path $ProjectRoot "Temp\UnityLockfile")) {
        Remove-Item (Join-Path $ProjectRoot "Temp\UnityLockfile") -Force
    }
    New-Item -ItemType Directory -Path (Join-Path $ProjectRoot "Logs") -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $ProjectRoot "Builds") -Force | Out-Null

    $args = @("-batchmode","-nographics","-quit","-projectPath",$ProjectRoot,"-executeMethod","Perceptron.Editor.PerceptronQuestBuildDeploy.BuildForQuest2Cli","-apkPath",$ApkPath,"-logFile",$BuildLog)
    if ($Development) { $args += "-developmentBuild" }

    Write-Host "==> Compilando Perceptron.apk..."
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $proc = Start-Process -FilePath $UnityExe -ArgumentList $args -Wait -PassThru
    $sw.Stop()
    if ($proc.ExitCode -ne 0 -or -not (Test-Path $ApkPath)) {
        Write-Host "[ERROR] Falló compilación (ExitCode=$($proc.ExitCode)). Últimos errores:"
        if (Test-Path $BuildLog) { Select-String -Path $BuildLog -Pattern "error CS|Build failed|Exception" | Select-Object -Last 20 }
        exit 1
    }
    $mb = [math]::Round((Get-Item $ApkPath).Length / 1MB, 1)
    Write-Host "[OK] Perceptron.apk compilado en $([math]::Round($sw.Elapsed.TotalSeconds, 1))s ($mb MB)."
}

if ($BuildOnly) { exit 0 }

$serial = Get-QuestDevice
if (-not $serial) { Write-Error "No se encontró Meta Quest 2 conectado vía ADB."; exit 1 }

Write-Host "==> Instalando Perceptron.apk en Meta Quest 2 ($serial)..."
& $AdbExe -s $serial install -r -d $ApkPath
if ($LASTEXITCODE -ne 0) { Write-Error "Falló adb install."; exit 1 }

Write-Host "==> Iniciando $PackageId en el visor..."
& $AdbExe -s $serial shell am start -S -n "$PackageId/$Activity"
Write-Host "[OK] Perceptron instalado y ejecutándose en Meta Quest 2 ($serial)."
