param(
    [Parameter(Mandatory=$true)][string]$ProjectPath,
    [Parameter(Mandatory=$true)][string]$PreservedPath
)

$ErrorActionPreference = 'Stop'
$ProjectPath = [IO.Path]::GetFullPath($ProjectPath)
$PreservedPath = [IO.Path]::GetFullPath($PreservedPath)
[IO.Directory]::CreateDirectory($PreservedPath) | Out-Null

function Get-YamlScalar([string]$Block, [string]$Name) {
    $match = [regex]::Match($Block, "(?m)^  $([regex]::Escape($Name)): (.+)$")
    if ($match.Success) { return $match.Groups[1].Value.Trim() }
    return $null
}

function Get-FileIdReference([string]$Block, [string]$Name) {
    $match = [regex]::Match($Block, "(?m)^  $([regex]::Escape($Name)): \{fileID: (-?\d+)(?:,|\})")
    if ($match.Success) { return $match.Groups[1].Value }
    return $null
}

$names = @('GameplayStage','TutorialStage1','TutorialStage2','TutorialStage3')
$reports = @()
foreach ($name in $names) {
    $source = [IO.Path]::Combine($ProjectPath, 'Assets', 'Scenes', "$name.unity")
    if (-not [IO.File]::Exists($source)) { throw "Missing source scene: $source" }
    $backup = [IO.Path]::Combine($PreservedPath, "$name.unity")
    if ([IO.File]::Exists($backup)) {
        $sourceHash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
        $backupHash = (Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash
        if ($sourceHash -ne $backupHash) { throw "Existing backup differs from source: $backup" }
    } else {
        [IO.File]::Copy($source, $backup, $false)
    }
    $hash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
    if ((Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash -ne $hash) {
        throw "Backup hash mismatch: $backup"
    }

    $text = [IO.File]::ReadAllText($source)
    $matches = [regex]::Matches($text, '(?ms)^--- !u!(\d+) &(-?\d+)(?: stripped)?\r?\n.*?(?=^--- !u!|\z)')
    $blocks = @{}
    foreach ($item in $matches) {
        $blocks[$item.Groups[2].Value] = [pscustomobject]@{
            classId = [int]$item.Groups[1].Value
            fileId = $item.Groups[2].Value
            yaml = $item.Value
        }
    }
    $localScripts = @($blocks.Values | Where-Object { $_.classId -eq 115 })
    $scriptIds = @($localScripts | Where-Object {
        $_.yaml -match '(?m)^  m_Name: CourtTrapezoidMesh\s*$'
    } | ForEach-Object { $_.fileId })
    $components = @()
    foreach ($block in @($blocks.Values | Where-Object { $_.classId -eq 114 })) {
        $scriptId = Get-FileIdReference $block.yaml 'm_Script'
        if ($scriptId -notin $scriptIds) { continue }
        $gameObjectId = Get-FileIdReference $block.yaml 'm_GameObject'
        $gameObject = $blocks[$gameObjectId]
        $transforms = @($blocks.Values | Where-Object {
            $_.classId -in @(4,224) -and (Get-FileIdReference $_.yaml 'm_GameObject') -eq $gameObjectId
        })
        $components += [pscustomobject]@{
            componentFileId = $block.fileId
            scriptFileId = $scriptId
            gameObjectFileId = $gameObjectId
            gameObjectName = if ($gameObject) { Get-YamlScalar $gameObject.yaml 'm_Name' } else { $null }
            componentYaml = $block.yaml
            gameObjectYaml = if ($gameObject) { $gameObject.yaml } else { $null }
            transformYaml = @($transforms | ForEach-Object { $_.yaml })
            localMonoScriptYaml = $blocks[$scriptId].yaml
        }
    }
    $report = [ordered]@{
        source = $source
        backup = $backup
        sha256 = $hash
        sceneBytes = (Get-Item -LiteralPath $source).Length
        yamlObjectCount = $blocks.Count
        localCourtMonoScriptCount = $scriptIds.Count
        courtComponentCount = $components.Count
        localCourtMonoScripts = @($scriptIds | ForEach-Object { $blocks[$_].yaml })
        components = $components
    }
    $jsonPath = [IO.Path]::Combine($PreservedPath, "$name.extracted.json")
    [IO.File]::WriteAllText($jsonPath, ($report | ConvertTo-Json -Depth 12))
    $reports += [pscustomobject]@{
        scene = $name; backup = $backup; extractedJson = $jsonPath;
        sha256 = $hash; courtComponentCount = $components.Count;
        localCourtMonoScriptCount = $scriptIds.Count
    }
    Write-Host "$name components=$($components.Count) localScripts=$($scriptIds.Count) sha256=$hash"
}
$indexPath = [IO.Path]::Combine($PreservedPath, 'index.json')
[IO.File]::WriteAllText($indexPath, ($reports | ConvertTo-Json -Depth 5))
Write-Host "Preserved index: $indexPath"
