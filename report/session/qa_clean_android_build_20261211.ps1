$ErrorActionPreference = 'Stop'
$root = 'Y:\Learn\ProjectTotNghiep'
$project = Join-Path $root 'presentation layer\TheSpike\My project'
$source = Join-Path $project 'Assets\Editor\GameBuilder.cs'
$apk = Join-Path $root 'Release\Android\TheSpikeCross-v1.0-arm64.apk'
$backup = Join-Path $root 'report\session\TheSpikeCross_release_clean_before_debug_20261211.apk'
$log = Join-Path $root 'report\session\qa_android_debug_clean_build_20261211.log'
$lockPath = Join-Path $root 'report\session\editor.lock'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe'
$originalHash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
$old = 'options = BuildOptions.None'
$new = $old.Replace('options = BuildOptions.None', 'options = BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.CleanBuildCache')
$lockStream = $null
$changed = $false
try {
    if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { throw 'Unity Editor already running' }
    $lockStream = [System.IO.File]::Open($lockPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes("QA clean Android build PID=$PID at $(Get-Date -Format s)")
    $lockStream.Write($bytes, 0, $bytes.Length)
    $lockStream.Flush()
    if (Test-Path -LiteralPath $backup) {
        if ((Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash) { throw "Existing backup differs: $backup" }
    } else {
        Copy-Item -LiteralPath $apk -Destination $backup
    }
    $text = [System.IO.File]::ReadAllText($source)
    $methodStart = $text.IndexOf('public static void BuildAndroidApk()')
    if ($methodStart -lt 0) { throw 'Android build method missing' }
    $prefix = $text.Substring(0, $methodStart)
    $suffix = $text.Substring($methodStart)
    if ($suffix.Split(@($old), [System.StringSplitOptions]::None).Length -ne 2) { throw 'Expected unique Android BuildOptions.None missing' }
    $suffix = $suffix.Replace($old, $new)
    [System.IO.File]::WriteAllText($source, $prefix + $suffix, (New-Object System.Text.UTF8Encoding($false)))
    $changed = $true
    Write-Output "Build starting $(Get-Date -Format s); backup=$backup; log=$log"
    $process = Start-Process -FilePath $unity -ArgumentList @('-batchmode','-nographics','-quit','-projectPath',('"' + $project + '"'),'-buildTarget','Android','-executeMethod','EditorTests.GameBuilder.BuildAndroidApk','-logFile',('"' + $log + '"')) -WindowStyle Hidden -Wait -PassThru
    $result = $process.ExitCode
    Write-Output "Unity exit=$result at $(Get-Date -Format s)"
    if ($result -ne 0) { throw "Unity build exit $result" }
}
finally {
    if ($changed) {
        $current = [System.IO.File]::ReadAllText($source)
        $methodStart = $current.IndexOf('public static void BuildAndroidApk()')
        if ($methodStart -lt 0 -or -not $current.Substring($methodStart).Contains($new)) { throw 'Cannot safely restore exact Android build option' }
        $prefix = $current.Substring(0, $methodStart)
        $suffix = $current.Substring($methodStart).Replace($new, $old)
        [System.IO.File]::WriteAllText($source, $prefix + $suffix, (New-Object System.Text.UTF8Encoding($false)))
        $finalHash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
        Write-Output "Source restored hash=$finalHash original=$originalHash"
    }
    if ($lockStream) { $lockStream.Dispose(); Remove-Item -LiteralPath $lockPath -Force }
}
