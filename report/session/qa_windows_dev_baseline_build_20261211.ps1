$ErrorActionPreference = 'Stop'
$root = 'Y:\Learn\ProjectTotNghiep'
$project = Join-Path $root 'presentation layer\TheSpike\My project'
$lockPath = Join-Path $root 'report\session\editor.lock'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe'
$log = Join-Path $root 'report\session\qa_windows_dev_baseline_build_20261211.log'
$lockStream = $null
try {
    if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { throw 'Unity Editor already running' }
    $lockStream = [System.IO.File]::Open($lockPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes("QA Windows baseline PID=$PID at $(Get-Date -Format s)")
    $lockStream.Write($bytes, 0, $bytes.Length)
    $lockStream.Flush()
    $process = Start-Process -FilePath $unity -ArgumentList @('-batchmode','-nographics','-quit','-projectPath',('"' + $project + '"'),'-buildTarget','StandaloneWindows64','-executeMethod','EditorTests.GameBuilder.BuildWindowsDevPlayer','-logFile',('"' + $log + '"')) -WindowStyle Hidden -Wait -PassThru
    Write-Output "Unity exit=$($process.ExitCode) at $(Get-Date -Format s); log=$log"
    if ($process.ExitCode -ne 0) { throw "Unity build exit $($process.ExitCode)" }
}
finally {
    if ($lockStream) { $lockStream.Dispose(); Remove-Item -LiteralPath $lockPath -Force }
}
