param([Parameter(Mandatory=$true)][ValidateSet('GameplayStage','TutorialStage1','TutorialStage2','TutorialStage3')][string]$SceneName)
$ErrorActionPreference = 'Stop'
$root = 'Y:\Learn\ProjectTotNghiep'
$project = Join-Path $root 'presentation layer\TheSpike\My project'
$output = Join-Path $root ('report\scene_crash_isolation\android_baseline\' + $SceneName)
$lockPath = Join-Path $root 'report\session\editor.lock'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe'
[System.IO.Directory]::CreateDirectory($output) | Out-Null
$empty = Join-Path $output 'remove-keys-empty.txt'
[System.IO.File]::WriteAllText($empty, '')
$apk = Join-Path $output 'baseline.apk'
$result = Join-Path $output 'build-result.json'
$log = Join-Path $output 'unity-build.log'
$runId = 'baseline_android_' + $SceneName.ToLowerInvariant()
$args = @('-batchmode','-nographics','-quit','-projectPath',('"' + $project + '"'),'-buildTarget','Android','-executeMethod','Diagnostics.SceneCrashIsolationBuilder.BuildFromCommandLine','-isoScene',('Assets/Scenes/' + $SceneName + '.unity'),'-isoRemoveKeys',('"' + $empty + '"'),'-isoTarget','Android','-isoOutput',('"' + $apk + '"'),'-isoRunId',$runId,'-isoResult',('"' + $result + '"'),'-isoDevelopment','true','-logFile',('"' + $log + '"'))
$lockStream = $null
try {
    $projectUnity = @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -match 'ProjectTotNghiep' })
    if ($projectUnity.Count -gt 0) { throw 'Target project Unity process already running' }
    $lockStream = [System.IO.File]::Open($lockPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes("QA Android isolation baseline $SceneName PID=$PID at $(Get-Date -Format s)")
    $lockStream.Write($bytes, 0, $bytes.Length)
    $lockStream.Flush()
    $process = Start-Process -FilePath $unity -ArgumentList $args -WindowStyle Hidden -PassThru
    $deadline = [DateTime]::UtcNow.AddMinutes(30)
    while (-not $process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Seconds 2
        $process.Refresh()
    }
    if (-not $process.HasExited) { throw "Unity timeout PID=$($process.Id)" }
    Write-Output "UnityBuildExit=$($process.ExitCode) scene=$SceneName completed=$(Get-Date -Format s)"
    if ($process.ExitCode -ne 0) { throw "Unity diagnostic build exit $($process.ExitCode); see $log" }
}
finally {
    if ($lockStream) { $lockStream.Dispose(); Remove-Item -LiteralPath $lockPath -Force }
}
