param(
    [Parameter(Mandatory=$true)][string]$UnityPath,
    [Parameter(Mandatory=$true)][string]$ProjectPath,
    [Parameter(Mandatory=$true)][string]$ScenePath,
    [ValidateSet('Android','StandaloneWindows64')][string]$Platform = 'Android',
    [string]$AndroidPackage,
    [string]$AdbPath = 'adb',
    [string]$CandidateType = 'CourtTrapezoidMesh$',
    [switch]$DevelopmentPlayer,
    [switch]$TemporaryStandaloneIl2Cpp,
    [string]$OutputRoot = '.\SceneCrashIsolationResults',
    [int]$RunTimeoutSeconds = 90,
    [int]$BuildTimeoutSeconds = 1800,
    [switch]$Resume
)

$ErrorActionPreference = 'Stop'
if ($Platform -eq 'Android' -and [string]::IsNullOrWhiteSpace($AndroidPackage)) {
    throw '-AndroidPackage is required for Android runs.'
}
$ProjectPath = (Resolve-Path -LiteralPath $ProjectPath).Path
$OutputRoot = [IO.Path]::GetFullPath($OutputRoot)
[IO.Directory]::CreateDirectory($OutputRoot) | Out-Null

function Quote-ProcessArgument([string]$Value) {
    return '"' + $Value.Replace('"','\"') + '"'
}

function Invoke-UnityBatch([string]$Method, [string[]]$ExtraArgs, [string]$LogPath) {
    $allArgs = @('-batchmode','-nographics','-quit','-projectPath',$ProjectPath,
        '-executeMethod',$Method,'-logFile',$LogPath) + $ExtraArgs
    $joined = ($allArgs | ForEach-Object { Quote-ProcessArgument $_ }) -join ' '
    $process = Start-Process -FilePath $UnityPath -ArgumentList $joined -PassThru -WindowStyle Hidden
    $deadline = [DateTime]::UtcNow.AddSeconds($BuildTimeoutSeconds)
    while (-not $process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Seconds 2
        $process.Refresh()
    }
    if (-not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
        throw "Unity batch timed out: $Method. See $LogPath"
    }
    if ($process.ExitCode -ne 0) {
        throw "Unity batch exited $($process.ExitCode): $Method. See $LogPath"
    }
}

function Get-VariantId([string[]]$Keys) {
    $identity = $ProjectPath + "`n" + $ScenePath + "`n" + $Platform + "`n" +
        $DevelopmentPlayer.IsPresent + "`n" + $TemporaryStandaloneIl2Cpp.IsPresent +
        "`n" + (($Keys | Sort-Object) -join "`n")
    $bytes = [Text.Encoding]::UTF8.GetBytes($identity)
    $hash = [Security.Cryptography.SHA256]::HashData($bytes)
    return [Convert]::ToHexString($hash).Substring(0,16).ToLowerInvariant()
}

function Read-Outcome([string]$LogPath) {
    if (-not [IO.File]::Exists($LogPath)) { return 'NO_LOG' }
    $content = [IO.File]::ReadAllText($LogPath)
    if ($content.Contains('phase=UNITY_ERROR')) { return 'UNITY_ERROR' }
    if ($content.Contains('phase=STABLE_60_FRAMES')) { return 'PASS' }
    if ($content -match 'FATAL EXCEPTION|signal 11|SIGSEGV|Fatal signal|Crash!!!') { return 'CRASH' }
    if ($content.Contains('phase=SCENE_LOADED')) { return 'EXIT_BEFORE_STABLE' }
    return 'NO_SCENE_CHECKPOINT'
}

function Invoke-Player([string]$BinaryPath, [string]$LogPath) {
    if ($Platform -eq 'StandaloneWindows64') {
        $process = Start-Process -FilePath $BinaryPath -ArgumentList @('-batchmode','-nographics','-logFile',
            (Quote-ProcessArgument $LogPath)) -PassThru -WindowStyle Hidden
        $deadline = [DateTime]::UtcNow.AddSeconds($RunTimeoutSeconds)
        while (-not $process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
            Start-Sleep -Seconds 2
            $process.Refresh()
            if ((Read-Outcome $LogPath) -eq 'PASS') { break }
        }
        if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
        if (-not [IO.File]::Exists($LogPath)) { [IO.File]::WriteAllText($LogPath, '') }
        return
    }

    & $AdbPath install -r $BinaryPath | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'adb install failed.' }
    & $AdbPath logcat -c | Out-Null
    & $AdbPath shell am force-stop $AndroidPackage | Out-Null
    & $AdbPath shell monkey -p $AndroidPackage -c android.intent.category.LAUNCHER 1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'adb launch failed.' }
    $deadline = [DateTime]::UtcNow.AddSeconds($RunTimeoutSeconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Seconds 3
        $log = (& $AdbPath logcat -d -v brief) -join "`n"
        [IO.File]::WriteAllText($LogPath, $log)
        if ((Read-Outcome $LogPath) -in @('PASS','UNITY_ERROR','CRASH')) { break }
    }
    & $AdbPath shell am force-stop $AndroidPackage | Out-Null
}

function Test-RemovalSet([string[]]$Keys) {
    $keys = @($Keys | Sort-Object -Unique)
    $id = Get-VariantId $keys
    $variantDir = [IO.Path]::Combine($OutputRoot, "run_$id")
    [IO.Directory]::CreateDirectory($variantDir) | Out-Null
    $resultFile = [IO.Path]::Combine($variantDir, 'outcome.json')
    if ($Resume -and [IO.File]::Exists($resultFile)) {
        return Get-Content -LiteralPath $resultFile -Raw | ConvertFrom-Json
    }
    $keyFile = [IO.Path]::Combine($variantDir, 'remove-keys.txt')
    [IO.File]::WriteAllLines($keyFile, $keys)
    $buildResult = [IO.Path]::Combine($variantDir, 'build-result.json')
    $buildLog = [IO.Path]::Combine($variantDir, 'unity-build.log')
    $playerLog = [IO.Path]::Combine($variantDir, 'player.log')
    $binary = if ($Platform -eq 'Android') {
        [IO.Path]::Combine($variantDir, 'isolation.apk')
    } else {
        [IO.Path]::Combine($variantDir, 'isolation.exe')
    }
    $outcome = 'BUILD_ERROR'
    $errorText = $null
    try {
        Invoke-UnityBatch 'Diagnostics.SceneCrashIsolationBuilder.BuildFromCommandLine' @(
            '-isoScene',$ScenePath,'-isoRemoveKeys',$keyFile,'-isoTarget',$Platform,
            '-isoOutput',$binary,'-isoRunId',$id,'-isoResult',$buildResult,
            '-isoDevelopment',([string]$DevelopmentPlayer.IsPresent).ToLowerInvariant(),
            '-isoTemporaryStandaloneIl2Cpp',([string]$TemporaryStandaloneIl2Cpp.IsPresent).ToLowerInvariant()) $buildLog
        Invoke-Player $binary $playerLog
        $outcome = Read-Outcome $playerLog
        if ($outcome -eq 'NO_SCENE_CHECKPOINT') { $outcome = 'TIMEOUT_OR_EARLY_EXIT' }
    } catch {
        $errorText = $_.ToString()
    }
    $record = [ordered]@{
        id = $id; scene = $ScenePath; platform = $Platform; removedKeys = $keys;
        outcome = $outcome; error = $errorText; buildResult = $buildResult;
        buildLog = $buildLog; playerLog = $playerLog; timestampUtc = [DateTime]::UtcNow.ToString('o')
    }
    [IO.File]::WriteAllText($resultFile, ($record | ConvertTo-Json -Depth 8))
    $runMarkdown = [IO.Path]::Combine($variantDir, 'outcome.md')
    $runLines = @(
        "# Scene isolation run $id", '',
        "- Scene: ``$ScenePath``", "- Platform: ``$Platform``",
        "- Removed components: $($keys.Count)", "- Outcome: **$outcome**",
        "- Build log: ``$buildLog``", "- Player log: ``$playerLog``", ''
    )
    if ($errorText) { $runLines += @('## Error', '', '```text', $errorText, '```') }
    [IO.File]::WriteAllLines($runMarkdown, $runLines)
    Write-Host "[SCENE_ISO] $id removed=$($keys.Count) outcome=$outcome"
    return [pscustomobject]$record
}

$catalogPath = [IO.Path]::Combine($OutputRoot, 'catalog.json')
if (-not ($Resume -and [IO.File]::Exists($catalogPath))) {
    Invoke-UnityBatch 'Diagnostics.SceneCrashIsolationBuilder.ExportCatalog' @(
        '-isoScene',$ScenePath,'-isoManifest',$catalogPath) ([IO.Path]::Combine($OutputRoot,'unity-catalog.log'))
}
$catalog = Get-Content -LiteralPath $catalogPath -Raw | ConvertFrom-Json
if ($catalog.scenePath -ne $ScenePath) {
    throw "Catalog scene $($catalog.scenePath) does not match requested $ScenePath. Use a new OutputRoot."
}
$candidates = @($catalog.components | Where-Object { $_.type -match $CandidateType })
if ($candidates.Count -eq 0) { throw "No candidate MonoBehaviours match $CandidateType" }
$allKeys = @($candidates | ForEach-Object { $_.key })
$baseline = Test-RemovalSet @()
if ($baseline.outcome -eq 'PASS') { throw 'Baseline passes: no crash reproduced. Results preserved.' }
if ($baseline.outcome -eq 'BUILD_ERROR') { throw "Baseline build failed: $($baseline.error)" }
$allRemoved = Test-RemovalSet $allKeys
if ($allRemoved.outcome -ne 'PASS') {
    throw "Removing all $($allKeys.Count) candidates did not pass ($($allRemoved.outcome)); see results."
}

# ddmin: shrink the set of removals that changes the failing baseline into a pass.
$current = @($allKeys)
$parts = 2
while ($current.Count -gt 1) {
    $chunkSize = [Math]::Ceiling($current.Count / [double]$parts)
    $reduced = $false
    for ($start = 0; $start -lt $current.Count; $start += $chunkSize) {
        $slice = @($current | Select-Object -Skip $start -First $chunkSize)
        $test = Test-RemovalSet $slice
        if ($test.outcome -eq 'PASS') {
            $current = $slice; $parts = 2; $reduced = $true; break
        }
        $complement = @($current | Where-Object { $_ -notin $slice })
        if ($complement.Count -gt 0) {
            $test = Test-RemovalSet $complement
            if ($test.outcome -eq 'PASS') {
                $current = $complement; $parts = [Math]::Max(2,$parts - 1); $reduced = $true; break
            }
        }
    }
    if ($reduced) { continue }
    if ($parts -ge $current.Count) { break }
    $parts = [Math]::Min($current.Count, $parts * 2)
}
$summary = [ordered]@{
    scene = $ScenePath; buildIndex = $catalog.buildIndex; platform = $Platform;
    baseline = $baseline.outcome; allRemoved = $allRemoved.outcome;
    minimalPassingRemovalKeys = $current; candidateType = $CandidateType;
    note = 'A passing removal set identifies a suspect set, not a proven stripping or crash root cause.'
}
$summaryPath = [IO.Path]::Combine($OutputRoot, 'summary.json')
[IO.File]::WriteAllText($summaryPath, ($summary | ConvertTo-Json -Depth 8))
$summaryMarkdown = [IO.Path]::Combine($OutputRoot, 'summary.md')
$lines = @(
    '# Scene Crash Isolation',
    '',
    "- Scene: ``$ScenePath`` (build index $($catalog.buildIndex))",
    "- Platform: ``$Platform``",
    "- Candidate type filter: ``$CandidateType``",
    "- Baseline: **$($baseline.outcome)**",
    "- All $($allKeys.Count) candidates removed: **$($allRemoved.outcome)**",
    "- Minimal passing removal count: **$($current.Count)**",
    '',
    '## Minimal passing removal keys',
    ''
)
$lines += @($current | ForEach-Object { "- ``$_``" })
$lines += @('', 'A passing removal set identifies suspects. Device crash evidence is required to prove the root cause.')
[IO.File]::WriteAllLines($summaryMarkdown, $lines)
Write-Host "[SCENE_ISO] Summary: $summaryPath"
