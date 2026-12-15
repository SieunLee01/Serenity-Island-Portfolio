# 스모크 테스트(PlayMode)를 Unity batchmode로 실행한다.
# 사용법: 유니티 에디터에서 이 프로젝트를 닫은 상태로 실행
#   powershell -ExecutionPolicy Bypass -File Tools\run-smoke-tests.ps1
# 결과: Logs\smoke-results.xml (NUnit 형식), Logs\smoke-editor.log

$ErrorActionPreference = 'Stop'
$projectPath = Split-Path -Parent $PSScriptRoot
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe'
$logDir = Join-Path $projectPath 'Logs'
New-Item -ItemType Directory -Force $logDir | Out-Null
$results = Join-Path $logDir 'smoke-results.xml'
$log = Join-Path $logDir 'smoke-editor.log'
if (Test-Path $results) { Remove-Item $results }

$p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList @(
    '-batchmode', '-projectPath', "`"$projectPath`"",
    '-runTests', '-testPlatform', 'PlayMode',
    '-testResults', "`"$results`"", '-logFile', "`"$log`""
)
Write-Host "Unity exit code: $($p.ExitCode)  (0=all passed, 2=some failed, other=error)"

# 컴파일 에러 요약
Select-String -Path $log -Pattern 'error CS\d+' | Select-Object -ExpandProperty Line -Unique

if (Test-Path $results) {
    [xml]$x = Get-Content $results -Encoding UTF8
    $run = $x.'test-run'
    Write-Host "Total: $($run.total)  Passed: $($run.passed)  Failed: $($run.failed)"
    $x.SelectNodes("//test-case[@result='Failed']") | ForEach-Object {
        Write-Host "--- FAILED: $($_.name)"
        Write-Host $_.failure.message.'#cdata-section'
    }
}
exit $p.ExitCode
