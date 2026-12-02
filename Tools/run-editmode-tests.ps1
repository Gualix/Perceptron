param(
    [string]$Filter = "Perceptron.Tests.EditMode"
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$UnityExe = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
$ResultsXml = Join-Path $ProjectRoot "Logs\nunit-editmode-results.xml"
$LogFile = Join-Path $ProjectRoot "Logs\nunit-editmode.log"

if (Get-Process -Name Unity -ErrorAction SilentlyContinue) {
    Write-Error "Unity Editor está abierto. Ciérralo antes de ejecutar pruebas CLI."
    exit 1
}
if (Test-Path (Join-Path $ProjectRoot "Temp\UnityLockfile")) {
    Remove-Item (Join-Path $ProjectRoot "Temp\UnityLockfile") -Force
}
New-Item -ItemType Directory -Path (Join-Path $ProjectRoot "Logs") -Force | Out-Null
if (Test-Path $ResultsXml) { Remove-Item $ResultsXml -Force }

Write-Host "Ejecutando EditMode tests (filtro='$Filter')..."
$args = @("-batchmode","-nographics","-projectPath",$ProjectRoot,"-runTests","-testPlatform","EditMode","-testFilter",$Filter,"-testResults",$ResultsXml,"-logFile",$LogFile)
$proc = Start-Process -FilePath $UnityExe -ArgumentList $args -Wait -PassThru
Write-Host "Unity exit code: $($proc.ExitCode)"

if (-not (Test-Path $ResultsXml)) {
    Write-Host "[ERROR] No se generó XML de resultados. Errores de compilación:"
    if (Test-Path $LogFile) { Select-String -Path $LogFile -Pattern "error CS|Exception" | Select-Object -Last 25 }
    exit 1
}

[xml]$xml = Get-Content $ResultsXml
$run = $xml.'test-run'
Write-Host "Resultados NUnit: total=$($run.total), passed=$($run.passed), failed=$($run.failed), skipped=$($run.skipped), duration=$($run.duration)s"
foreach ($tc in $xml.SelectNodes("//test-case")) {
    Write-Host "  [$($tc.result)] $($tc.fullname)"
    if ($tc.result -ne "Passed" -and $tc.failure) {
        Write-Host "    FAIL: $($tc.failure.message.'#cdata-section')"
    }
}
if ([int]$run.failed -gt 0 -or [int]$run.total -eq 0) { exit 1 }
exit 0
