# Phase 1 Read-Only CourtTrapezoidMesh & Court Hierarchy Extractor
# Parses EditorBuildSettings.asset + GameplayStage, TutorialStage1..3, and New Scene YAML
# Saves full-precision master JSON to extracted_court_trapezoid_data.json

$ErrorActionPreference = "Stop"

$projRoot   = "y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project"
$backupRoot = "y:\Learn\ProjectTotNghiep\report\backups\court_trapezoid_backup_20261211"
$outJson    = Join-Path $backupRoot "extracted_court_trapezoid_data.json"

# 1. Build GUID -> Asset Path dictionary (fast stream reader reading first 3 lines of .meta files)
Write-Host "Indexing .meta GUIDs across Assets, Packages, and Library/PackageCache..."
$guidMap = @{}
$metaRoots = @(
    @{ Root = (Join-Path $projRoot "Assets"); Prefix = "Assets" },
    @{ Root = (Join-Path $projRoot "Packages"); Prefix = "Packages" },
    @{ Root = (Join-Path $projRoot "Library\PackageCache"); Prefix = "Library/PackageCache" }
)

foreach ($mr in $metaRoots) {
    if (-not (Test-Path $mr.Root)) { continue }
    foreach ($mf in [System.IO.Directory]::EnumerateFiles($mr.Root, "*.meta", [System.IO.SearchOption]::AllDirectories)) {
        $sr = [System.IO.StreamReader]::new($mf)
        try {
            for ($li = 0; $li -lt 4 -and -not $sr.EndOfStream; $li++) {
                $ln = $sr.ReadLine()
                if ($ln -ne $null -and $ln.StartsWith("guid: ")) {
                    $g = $ln.Substring(6).Trim().ToLowerInvariant()
                    if ($g.Length -eq 32 -and -not $guidMap.ContainsKey($g)) {
                        $assetFull = $mf.Substring(0, $mf.Length - 5)
                        $relInside = $assetFull.Substring($mr.Root.Length + 1).Replace('\','/')
                        $logicalPath = "$($mr.Prefix)/$relInside"
                        if ($mr.Prefix -eq "Library/PackageCache" -and $relInside -match '^([^/@]+)@[^/]+/(.+)$') {
                            $logicalPath = "Packages/$($Matches[1])/$($Matches[2])"
                        }
                        $guidMap[$g] = $logicalPath
                    }
                    break
                }
            }
        } finally {
            $sr.Dispose()
        }
    }
}
Write-Host ("Indexed {0} asset GUIDs." -f $guidMap.Count)

function Resolve-AssetRef([string]$rawRef) {
    if ([string]::IsNullOrWhiteSpace($rawRef)) { return $null }
    $fileId = $null
    $guid   = $null
    $type   = $null
    if ($rawRef -match 'fileID:\s*(-?\d+)') { $fileId = [int64]$Matches[1] }
    if ($rawRef -match 'guid:\s*([0-9a-fA-F]{32})') { $guid = $Matches[1].ToLowerInvariant() }
    if ($rawRef -match 'type:\s*(-?\d+)') { $type = [int]$Matches[1] }
    $assetPath = if ($guid -and $guidMap.ContainsKey($guid)) { $guidMap[$guid] } else { $null }
    $assetName = if ($assetPath) { [System.IO.Path]::GetFileNameWithoutExtension($assetPath) } else { $null }
    return [ordered]@{
        fileID            = $fileId
        guid              = $guid
        type              = $type
        resolvedAssetPath = $assetPath
        resolvedAssetName = $assetName
        raw               = $rawRef.Trim()
    }
}

function Parse-Vec2([string]$raw) {
    if ($raw -match '\{\s*x:\s*([^,}]+),\s*y:\s*([^}]+)\}') {
        $xs = $Matches[1].Trim()
        $ys = $Matches[2].Trim()
        return [ordered]@{
            x    = [double]::Parse($xs, [System.Globalization.CultureInfo]::InvariantCulture)
            y    = [double]::Parse($ys, [System.Globalization.CultureInfo]::InvariantCulture)
            rawX = $xs
            rawY = $ys
        }
    }
    return $null
}

function Parse-Vec3([string]$raw) {
    if ($raw -match '\{\s*x:\s*([^,}]+),\s*y:\s*([^,}]+),\s*z:\s*([^}]+)\}') {
        $xs = $Matches[1].Trim()
        $ys = $Matches[2].Trim()
        $zs = $Matches[3].Trim()
        return [ordered]@{
            x    = [double]::Parse($xs, [System.Globalization.CultureInfo]::InvariantCulture)
            y    = [double]::Parse($ys, [System.Globalization.CultureInfo]::InvariantCulture)
            z    = [double]::Parse($zs, [System.Globalization.CultureInfo]::InvariantCulture)
            rawX = $xs
            rawY = $ys
            rawZ = $zs
        }
    }
    return $null
}

function Parse-Quat([string]$raw) {
    if ($raw -match '\{\s*x:\s*([^,}]+),\s*y:\s*([^,}]+),\s*z:\s*([^,}]+),\s*w:\s*([^}]+)\}') {
        $xs = $Matches[1].Trim()
        $ys = $Matches[2].Trim()
        $zs = $Matches[3].Trim()
        $ws = $Matches[4].Trim()
        return [ordered]@{
            x    = [double]::Parse($xs, [System.Globalization.CultureInfo]::InvariantCulture)
            y    = [double]::Parse($ys, [System.Globalization.CultureInfo]::InvariantCulture)
            z    = [double]::Parse($zs, [System.Globalization.CultureInfo]::InvariantCulture)
            w    = [double]::Parse($ws, [System.Globalization.CultureInfo]::InvariantCulture)
            rawX = $xs
            rawY = $ys
            rawZ = $zs
            rawW = $ws
        }
    }
    return $null
}

function Parse-Color([string]$raw) {
    if ($raw -match '\{\s*r:\s*([^,}]+),\s*g:\s*([^,}]+),\s*b:\s*([^,}]+),\s*a:\s*([^}]+)\}') {
        $rs = $Matches[1].Trim()
        $gs = $Matches[2].Trim()
        $bs = $Matches[3].Trim()
        $as = $Matches[4].Trim()
        return [ordered]@{
            r    = [double]::Parse($rs, [System.Globalization.CultureInfo]::InvariantCulture)
            g    = [double]::Parse($gs, [System.Globalization.CultureInfo]::InvariantCulture)
            b    = [double]::Parse($bs, [System.Globalization.CultureInfo]::InvariantCulture)
            a    = [double]::Parse($as, [System.Globalization.CultureInfo]::InvariantCulture)
            rawR = $rs
            rawG = $gs
            rawB = $bs
            rawA = $as
        }
    }
    return $null
}

function Get-Prop([string]$block, [string]$key) {
    if ($block -match "(?m)^  $([regex]::Escape($key)):\s*(.*)$") {
        return $Matches[1].Trim()
    }
    return $null
}

# 2. Parse EditorBuildSettings.asset for build indices
$ebsPath = Join-Path $projRoot "ProjectSettings\EditorBuildSettings.asset"
$ebsRaw = [System.IO.File]::ReadAllText($ebsPath)
$buildIndexByPath = @{}
$enabledIndex = 0
$ebsMatches = [regex]::Matches($ebsRaw, '(?m)^\s*-\s*enabled:\s*(\d+)\s*\r?\n\s*path:\s*([^\r\n]+)\s*\r?\n\s*guid:\s*([0-9a-fA-F]+)')
foreach ($m in $ebsMatches) {
    $en = [int]$m.Groups[1].Value
    $sp = $m.Groups[2].Value.Trim()
    $sg = $m.Groups[3].Value.Trim().ToLowerInvariant()
    $bIdx = if ($en -eq 1) { $enabledIndex++ } else { -1 }
    $buildIndexByPath[$sp] = [ordered]@{
        enabled    = ($en -eq 1)
        buildIndex = $bIdx
        guid       = $sg
    }
}

# 3. Parse Scene Helper
function Extract-SceneData([string]$relScenePath, [bool]$isTargetDedicatedScene) {
    $fullPath = Join-Path $projRoot ($relScenePath -replace '/','\')
    $sha256   = (Get-FileHash -LiteralPath $fullPath -Algorithm SHA256).Hash.ToLowerInvariant()
    $sizeBytes = (Get-Item -LiteralPath $fullPath).Length
    $raw = [System.IO.File]::ReadAllText($fullPath)

    $gameObjects   = @{}
    $transforms    = @{}
    $rectTransforms = @{}
    $monoScripts   = @{}
    $monoBehaviours = @{}
    $meshFilters   = @{}
    $meshRenderers = @{}
    $lineRenderers = @{}
    $spriteRenderers = @{}
    $otherComponents = @{}

    $chunks = [regex]::Split($raw, '(?m)^--- !u!')
    for ($c = 1; $c -lt $chunks.Count; $c++) {
        $chunk = $chunks[$c]
        $nl = $chunk.IndexOf("`n")
        if ($nl -lt 0) { continue }
        $header = $chunk.Substring(0, $nl).Trim()
        $body   = $chunk.Substring($nl + 1)

        if ($header -notmatch '^(\d+)\s+&(-?\d+)') { continue }
        $classId = [int]$Matches[1]
        $fileId  = [int64]$Matches[2]

        switch ($classId) {
            1 {
                $compIds = [System.Collections.Generic.List[int64]]::new()
                foreach ($cm in [regex]::Matches($body, '-\s*component:\s*\{fileID:\s*(-?\d+)\}')) {
                    $compIds.Add([int64]$cm.Groups[1].Value)
                }
                $gameObjects[$fileId] = [ordered]@{
                    fileID       = $fileId
                    name         = (Get-Prop $body "m_Name")
                    isActive     = ([int](Get-Prop $body "m_IsActive") -eq 1)
                    layer        = [int](Get-Prop $body "m_Layer")
                    tagString    = (Get-Prop $body "m_TagString")
                    hideFlags    = [int](Get-Prop $body "m_ObjectHideFlags")
                    staticFlags  = [int](Get-Prop $body "m_StaticEditorFlags")
                    componentIds = $compIds.ToArray()
                }
            }
            4 {
                $childIds = [System.Collections.Generic.List[int64]]::new()
                if ($body -match '(?ms)^  m_Children:\s*\r?\n((?:  -\s*\{fileID:\s*-?\d+\}\s*\r?\n)+)') {
                    foreach ($chm in [regex]::Matches($Matches[1], '\{fileID:\s*(-?\d+)\}')) {
                        $childIds.Add([int64]$chm.Groups[1].Value)
                    }
                }
                $goRef = Get-Prop $body "m_GameObject"
                $goId = if ($goRef -match 'fileID:\s*(-?\d+)') { [int64]$Matches[1] } else { 0L }
                $fatherRef = Get-Prop $body "m_Father"
                $fatherId = if ($fatherRef -match 'fileID:\s*(-?\d+)') { [int64]$Matches[1] } else { 0L }
                $transforms[$fileId] = [ordered]@{
                    fileID                    = $fileId
                    classId                   = 4
                    gameObjectFileId          = $goId
                    fatherTransformFileId     = $fatherId
                    childrenTransformFileIds  = $childIds.ToArray()
                    localPosition             = (Parse-Vec3 (Get-Prop $body "m_LocalPosition"))
                    localRotation             = (Parse-Quat (Get-Prop $body "m_LocalRotation"))
                    localScale                = (Parse-Vec3 (Get-Prop $body "m_LocalScale"))
                    localEulerAnglesHint      = (Parse-Vec3 (Get-Prop $body "m_LocalEulerAnglesHint"))
                    constrainProportionsScale = ([int](Get-Prop $body "m_ConstrainProportionsScale") -eq 1)
                    hideFlags                 = [int](Get-Prop $body "m_ObjectHideFlags")
                }
            }
            224 {
                $childIds = [System.Collections.Generic.List[int64]]::new()
                if ($body -match '(?ms)^  m_Children:\s*\r?\n((?:  -\s*\{fileID:\s*-?\d+\}\s*\r?\n)+)') {
                    foreach ($chm in [regex]::Matches($Matches[1], '\{fileID:\s*(-?\d+)\}')) {
                        $childIds.Add([int64]$chm.Groups[1].Value)
                    }
                }
                $goRef = Get-Prop $body "m_GameObject"
                $goId = if ($goRef -match 'fileID:\s*(-?\d+)') { [int64]$Matches[1] } else { 0L }
                $fatherRef = Get-Prop $body "m_Father"
                $fatherId = if ($fatherRef -match 'fileID:\s*(-?\d+)') { [int64]$Matches[1] } else { 0L }
                $rectTransforms[$fileId] = [ordered]@{
                    fileID                   = $fileId
                    classId                  = 224
                    gameObjectFileId         = $goId
                    fatherTransformFileId    = $fatherId
                    childrenTransformFileIds = $childIds.ToArray()
                    localPosition            = (Parse-Vec3 (Get-Prop $body "m_LocalPosition"))
                    localRotation            = (Parse-Quat (Get-Prop $body "m_LocalRotation"))
                    localScale               = (Parse-Vec3 (Get-Prop $body "m_LocalScale"))
                }
            }
            115 {
                $monoScripts[$fileId] = [ordered]@{
                    fileID         = $fileId
                    m_Name         = (Get-Prop $body "m_Name")
                    m_ClassName    = (Get-Prop $body "m_ClassName")
                    m_Namespace    = (Get-Prop $body "m_Namespace")
                    m_AssemblyName = (Get-Prop $body "m_AssemblyName")
                    m_ExecutionOrder = [int](Get-Prop $body "m_ExecutionOrder")
                    m_Type         = [int](Get-Prop $body "m_Type")
                    m_ObjectHideFlags = [int](Get-Prop $body "m_ObjectHideFlags")
                }
            }
            114 {
                $goRef = Get-Prop $body "m_GameObject"
                $goId = if ($goRef -match 'fileID:\s*(-?\d+)') { [int64]$Matches[1] } else { 0L }
                $monoBehaviours[$fileId] = [ordered]@{
                    fileID               = $fileId
                    gameObjectFileId     = $goId
                    m_Enabled            = ([int](Get-Prop $body "m_Enabled") -eq 1)
                    m_Script             = (Resolve-AssetRef (Get-Prop $body "m_Script"))
                    m_EditorClassIdentifier = (Get-Prop $body "m_EditorClassIdentifier")
                    hideFlags            = [int](Get-Prop $body "m_ObjectHideFlags")
                    rawBody              = $body
                }
            }
            33 {
                $goRef = Get-Prop $body "m_GameObject"
                $goId = if ($goRef -match 'fileID:\s*(-?\d+)') { [int64]$Matches[1] } else { 0L }
                $meshFilters[$fileId] = [ordered]@{
                    fileID           = $fileId
                    gameObjectFileId = $goId
                    m_Mesh           = (Resolve-AssetRef (Get-Prop $body "m_Mesh"))
                    hideFlags        = [int](Get-Prop $body "m_ObjectHideFlags")
                }
            }
            23 {
                $goRef = Get-Prop $body "m_GameObject"
                $goId = if ($goRef -match 'fileID:\s*(-?\d+)') { [int64]$Matches[1] } else { 0L }
                $mats = @()
                if ($body -match '(?ms)^  m_Materials:\s*\r?\n((?:  -\s*\{[^\r\n]+\}\s*\r?\n)+)') {
                    foreach ($mm in [regex]::Matches($Matches[1], '\{[^\r\n]+\}')) {
                        $mats += (Resolve-AssetRef $mm.Value)
                    }
                }
                $meshRenderers[$fileId] = [ordered]@{
                    fileID                = $fileId
                    gameObjectFileId      = $goId
                    m_Enabled             = ([int](Get-Prop $body "m_Enabled") -eq 1)
                    m_CastShadows         = [int](Get-Prop $body "m_CastShadows")
                    m_ReceiveShadows      = [int](Get-Prop $body "m_ReceiveShadows")
                    m_DynamicOccludee     = [int](Get-Prop $body "m_DynamicOccludee")
                    m_StaticShadowCaster  = [int](Get-Prop $body "m_StaticShadowCaster")
                    m_MotionVectors       = [int](Get-Prop $body "m_MotionVectors")
                    m_LightProbeUsage     = [int](Get-Prop $body "m_LightProbeUsage")
                    m_ReflectionProbeUsage = [int](Get-Prop $body "m_ReflectionProbeUsage")
                    m_RayTracingMode      = [int](Get-Prop $body "m_RayTracingMode")
                    m_RenderingLayerMask  = [int64](Get-Prop $body "m_RenderingLayerMask")
                    m_RendererPriority    = [int](Get-Prop $body "m_RendererPriority")
                    m_Materials           = $mats
                    m_SortingLayerID      = [int64](Get-Prop $body "m_SortingLayerID")
                    m_SortingLayer        = [int](Get-Prop $body "m_SortingLayer")
                    m_SortingOrder        = [int](Get-Prop $body "m_SortingOrder")
                    m_MaskInteraction     = [int](Get-Prop $body "m_MaskInteraction")
                    hideFlags             = [int](Get-Prop $body "m_ObjectHideFlags")
                }
            }
            120 {
                $goRef = Get-Prop $body "m_GameObject"
                $goId = if ($goRef -match 'fileID:\s*(-?\d+)') { [int64]$Matches[1] } else { 0L }
                $mats = @()
                if ($body -match '(?ms)^  m_Materials:\s*\r?\n((?:  -\s*\{[^\r\n]+\}\s*\r?\n)+)') {
                    foreach ($mm in [regex]::Matches($Matches[1], '\{[^\r\n]+\}')) {
                        $mats += (Resolve-AssetRef $mm.Value)
                    }
                }
                $positions = @()
                if ($body -match '(?ms)^  m_Positions:\s*\r?\n((?:  -\s*\{[^\r\n]+\}\s*\r?\n)+)') {
                    foreach ($pm in [regex]::Matches($Matches[1], '\{[^\r\n]+\}')) {
                        $positions += (Parse-Vec3 $pm.Value)
                    }
                }
                $widths = @()
                foreach ($wm in [regex]::Matches($body, '(?m)^\s*value:\s*([-+0-9.eE]+)\s*$')) {
                    $widths += [double]::Parse($wm.Groups[1].Value, [System.Globalization.CultureInfo]::InvariantCulture)
                }
                $key0 = $null
                $key1 = $null
                if ($body -match '(?m)^\s*key0:\s*(\{[^\r\n]+\})') { $key0 = Parse-Color $Matches[1] }
                if ($body -match '(?m)^\s*key1:\s*(\{[^\r\n]+\})') { $key1 = Parse-Color $Matches[1] }
                $lineRenderers[$fileId] = [ordered]@{
                    fileID          = $fileId
                    gameObjectFileId = $goId
                    m_Enabled       = ([int](Get-Prop $body "m_Enabled") -eq 1)
                    m_SortingLayerID = [int64](Get-Prop $body "m_SortingLayerID")
                    m_SortingOrder  = [int](Get-Prop $body "m_SortingOrder")
                    m_UseWorldSpace = ([int](Get-Prop $body "m_UseWorldSpace") -eq 1)
                    m_Loop          = ([int](Get-Prop $body "m_Loop") -eq 1)
                    m_Materials     = $mats
                    widthCurveValues = $widths
                    colorKey0       = $key0
                    colorKey1       = $key1
                    m_Positions     = $positions
                }
            }
            212 {
                $goRef = Get-Prop $body "m_GameObject"
                $goId = if ($goRef -match 'fileID:\s*(-?\d+)') { [int64]$Matches[1] } else { 0L }
                $mats = @()
                if ($body -match '(?ms)^  m_Materials:\s*\r?\n((?:  -\s*\{[^\r\n]+\}\s*\r?\n)+)') {
                    foreach ($mm in [regex]::Matches($Matches[1], '\{[^\r\n]+\}')) {
                        $mats += (Resolve-AssetRef $mm.Value)
                    }
                }
                $spriteRenderers[$fileId] = [ordered]@{
                    fileID          = $fileId
                    gameObjectFileId = $goId
                    m_Enabled       = ([int](Get-Prop $body "m_Enabled") -eq 1)
                    m_Sprite        = (Resolve-AssetRef (Get-Prop $body "m_Sprite"))
                    m_Color         = (Parse-Color (Get-Prop $body "m_Color"))
                    m_SortingLayerID = [int64](Get-Prop $body "m_SortingLayerID")
                    m_SortingOrder  = [int](Get-Prop $body "m_SortingOrder")
                    m_DrawMode      = [int](Get-Prop $body "m_DrawMode")
                    m_Materials     = $mats
                }
            }
            default {
                $goRef = Get-Prop $body "m_GameObject"
                if ($goRef -match 'fileID:\s*(-?\d+)') {
                    $otherComponents[$fileId] = [ordered]@{
                        fileID = $fileId
                        classId = $classId
                        gameObjectFileId = [int64]$Matches[1]
                    }
                }
            }
        }
    }

    # Build lookup maps
    $allTransforms = @{}
    foreach ($k in $transforms.Keys) { $allTransforms[$k] = $transforms[$k] }
    foreach ($k in $rectTransforms.Keys) { $allTransforms[$k] = $rectTransforms[$k] }

    $goToTransform = @{}
    foreach ($tId in $allTransforms.Keys) {
        $tr = $allTransforms[$tId]
        $goToTransform[$tr.gameObjectFileId] = $tr
    }

    function Get-HierarchyPath([int64]$trId) {
        $parts = [System.Collections.Generic.List[string]]::new()
        $curr = $trId
        $guard = 0
        while ($curr -ne 0 -and $allTransforms.ContainsKey($curr) -and $guard -lt 64) {
            $t = $allTransforms[$curr]
            $go = $gameObjects[$t.gameObjectFileId]
            $parts.Add($go.name)
            $curr = $t.fatherTransformFileId
            $guard++
        }
        $parts.Reverse()
        return ($parts -join "/")
    }

    function Get-SiblingIndex([int64]$trId) {
        if (-not $allTransforms.ContainsKey($trId)) { return -1 }
        $t = $allTransforms[$trId]
        $parentTrId = $t.fatherTransformFileId
        if ($parentTrId -eq 0 -or -not $allTransforms.ContainsKey($parentTrId)) { return -1 }
        $p = $allTransforms[$parentTrId]
        $arr = $p.childrenTransformFileIds
        for ($idx = 0; $idx -lt $arr.Count; $idx++) {
            if ($arr[$idx] -eq $trId) { return $idx }
        }
        return -1
    }

    function Get-AncestorChain([int64]$trId) {
        $chain = @()
        if (-not $allTransforms.ContainsKey($trId)) { return $chain }
        $curr = $allTransforms[$trId].fatherTransformFileId
        $guard = 0
        while ($curr -ne 0 -and $allTransforms.ContainsKey($curr) -and $guard -lt 64) {
            $t = $allTransforms[$curr]
            $go = $gameObjects[$t.gameObjectFileId]
            $chain += [ordered]@{
                hierarchyPath    = (Get-HierarchyPath $curr)
                gameObjectName   = $go.name
                gameObjectFileId = $go.fileID
                transformFileId  = $t.fileID
                localPosition    = $t.localPosition
                localRotation    = $t.localRotation
                localScale       = $t.localScale
            }
            $curr = $t.fatherTransformFileId
            $guard++
        }
        [array]::Reverse($chain)
        return $chain
    }

    # Embedded !u!115 MonoScripts list
    $embeddedMonoScripts = @()
    foreach ($msId in ($monoScripts.Keys | Sort-Object)) {
        $embeddedMonoScripts += $monoScripts[$msId]
    }

    # Locate CourtLineRenderer MonoBehaviour
    $courtMb = $null
    foreach ($mbId in $monoBehaviours.Keys) {
        $mb = $monoBehaviours[$mbId]
        $isClr = ($mb.m_EditorClassIdentifier -like "*CourtLineRenderer*") -or
                 ($mb.m_Script -and $mb.m_Script.guid -eq "905247ea6b9063c40a1c079c2b435ee2" -and $mb.rawBody -match 'preserveSceneTransforms|lineWidth')
        if ($isClr) {
            $courtMb = $mb
            break
        }
    }

    $courtSection = $null
    if ($courtMb -ne $null) {
        $courtGo = $gameObjects[$courtMb.gameObjectFileId]
        $courtTr = $goToTransform[$courtGo.fileID]
        $b = $courtMb.rawBody
        $extBgRef = Resolve-AssetRef (Get-Prop $b "externalStageBackgroundRenderer")
        $extBgTargetInfo = $null
        if ($extBgRef -and $extBgRef.fileID -ne 0 -and $spriteRenderers.ContainsKey($extBgRef.fileID)) {
            $extSr = $spriteRenderers[$extBgRef.fileID]
            $extGo = $gameObjects[$extSr.gameObjectFileId]
            $extTr = $goToTransform[$extGo.fileID]
            $extBgTargetInfo = [ordered]@{
                spriteRendererFileId = $extSr.fileID
                gameObjectFileId     = $extGo.fileID
                gameObjectName       = $extGo.name
                hierarchyPath        = (Get-HierarchyPath $extTr.fileID)
                localPosition        = $extTr.localPosition
                localScale           = $extTr.localScale
                sortingOrder         = $extSr.m_SortingOrder
                sprite               = $extSr.m_Sprite
                materials            = $extSr.m_Materials
            }
        }

        # Walk entire Court hierarchy recursively in m_Children sibling order
        function Dump-CourtSubtree([int64]$trId) {
            $tr = $allTransforms[$trId]
            $go = $gameObjects[$tr.gameObjectFileId]
            $path = Get-HierarchyPath $trId
            $sib = Get-SiblingIndex $trId

            $compSummaries = @()
            $lrData = $null
            $srData = $null
            $mfData = $null
            $mrData = $null
            $mbList = @()

            foreach ($cid in $go.componentIds) {
                if ($allTransforms.ContainsKey($cid)) {
                    $compSummaries += "Transform($cid)"
                } elseif ($meshFilters.ContainsKey($cid)) {
                    $compSummaries += "MeshFilter($cid)"
                    $mfData = $meshFilters[$cid]
                } elseif ($meshRenderers.ContainsKey($cid)) {
                    $compSummaries += "MeshRenderer($cid)"
                    $mrData = $meshRenderers[$cid]
                } elseif ($lineRenderers.ContainsKey($cid)) {
                    $compSummaries += "LineRenderer($cid)"
                    $lrData = $lineRenderers[$cid]
                } elseif ($spriteRenderers.ContainsKey($cid)) {
                    $compSummaries += "SpriteRenderer($cid)"
                    $srData = $spriteRenderers[$cid]
                } elseif ($monoBehaviours.ContainsKey($cid)) {
                    $m = $monoBehaviours[$cid]
                    $cls = $m.m_EditorClassIdentifier
                    if ([string]::IsNullOrWhiteSpace($cls) -and $m.m_Script -and $monoScripts.ContainsKey($m.m_Script.fileID)) {
                        $ms = $monoScripts[$m.m_Script.fileID]
                        $cls = "$($ms.m_Namespace).$($ms.m_ClassName)"
                    }
                    $compSummaries += "MonoBehaviour($cid : $cls)"
                    $mbList += [ordered]@{
                        fileID = $cid
                        editorClassIdentifier = $m.m_EditorClassIdentifier
                        script = $m.m_Script
                        enabled = $m.m_Enabled
                    }
                } elseif ($otherComponents.ContainsKey($cid)) {
                    $oc = $otherComponents[$cid]
                    $compSummaries += "ClassId_$($oc.classId)($cid)"
                }
            }

            $childNodes = @()
            foreach ($chTrId in $tr.childrenTransformFileIds) {
                $childNodes += (Dump-CourtSubtree $chTrId)
            }

            return [ordered]@{
                hierarchyPath    = $path
                name             = $go.name
                siblingIndex     = $sib
                gameObjectFileId = $go.fileID
                transformFileId  = $tr.fileID
                isActive         = $go.isActive
                layer            = $go.layer
                tagString        = $go.tagString
                localPosition    = $tr.localPosition
                localRotation    = $tr.localRotation
                localScale       = $tr.localScale
                components       = $compSummaries
                lineRenderer     = $lrData
                spriteRenderer   = $srData
                meshFilter       = $mfData
                meshRenderer     = $mrData
                monoBehaviours   = $mbList
                children         = $childNodes
            }
        }

        $courtTree = Dump-CourtSubtree $courtTr.fileID

        $courtSection = [ordered]@{
            hierarchyPath        = (Get-HierarchyPath $courtTr.fileID)
            gameObjectFileId     = $courtGo.fileID
            transformFileId      = $courtTr.fileID
            monoBehaviourFileId  = $courtMb.fileID
            isActive             = $courtGo.isActive
            layer                = $courtGo.layer
            tagString            = $courtGo.tagString
            localPosition        = $courtTr.localPosition
            localRotation        = $courtTr.localRotation
            localEulerAnglesHint = $courtTr.localEulerAnglesHint
            localScale           = $courtTr.localScale
            serializedFields     = [ordered]@{
                m_Enabled                        = $courtMb.m_Enabled
                m_Script                         = $courtMb.m_Script
                lineMaterial                     = (Resolve-AssetRef (Get-Prop $b "lineMaterial"))
                arenaBackgroundSprite            = (Resolve-AssetRef (Get-Prop $b "arenaBackgroundSprite"))
                externalStageBackgroundRenderer  = $extBgRef
                externalStageBackgroundTarget    = $extBgTargetInfo
                autoFitExternalBackgroundToArena = (Get-Prop $b "autoFitExternalBackgroundToArena")
                preserveSceneTransforms          = (Get-Prop $b "preserveSceneTransforms")
                lastEditorCourtPosition          = (Parse-Vec3 (Get-Prop $b "lastEditorCourtPosition"))
                hasLastEditorCourtPosition       = (Get-Prop $b "hasLastEditorCourtPosition")
                lineWidth                        = (Get-Prop $b "lineWidth")
                perspectiveTaper                 = (Get-Prop $b "perspectiveTaper")
                lineColor                        = (Parse-Color (Get-Prop $b "lineColor"))
                courtColor                       = (Parse-Color (Get-Prop $b "courtColor"))
                frontZoneColor                   = (Parse-Color (Get-Prop $b "frontZoneColor"))
                freeZoneColor                    = (Parse-Color (Get-Prop $b "freeZoneColor"))
                playAreaOutlineColor             = (Parse-Color (Get-Prop $b "playAreaOutlineColor"))
                skyTop                           = (Parse-Color (Get-Prop $b "skyTop"))
                skyBottom                        = (Parse-Color (Get-Prop $b "skyBottom"))
            }
            hierarchyTree        = $courtTree
        }
    }

    # Authoritative CourtLineRenderer geometry recovery table (only used if a field is missing/incomplete in YAML)
    $d = 1.35
    $taper = 0.065
    $xEndL = -9.0; $xEndR = 9.0; $x3L = -3.0; $x3R = 3.0; $xNet = 0.0
    $xEndNearL = $xEndL * (1.0 + $taper) # -9.585
    $xEndNearR = $xEndR * (1.0 + $taper) #  9.585
    $xEndFarL  = $xEndL * (1.0 - $taper) # -8.415
    $xEndFarR  = $xEndR * (1.0 - $taper) #  8.415
    $x3NearL   = $x3L * (1.0 + $taper)   # -3.195
    $x3NearR   = $x3R * (1.0 + $taper)   #  3.195
    $x3FarL    = $x3L * (1.0 - $taper)   # -2.805
    $x3FarR    = $x3R * (1.0 - $taper)   #  2.805

    # Extract all CourtTrapezoidMesh instances
    $trapezoids = @()
    foreach ($mbId in ($monoBehaviours.Keys | Sort-Object)) {
        $mb = $monoBehaviours[$mbId]
        $scriptFileId = if ($mb.m_Script) { $mb.m_Script.fileID } else { 0L }
        $pointsToTrapMonoScript = ($monoScripts.ContainsKey($scriptFileId) -and $monoScripts[$scriptFileId].m_ClassName -eq "CourtTrapezoidMesh")
        $isTrap = $pointsToTrapMonoScript -or
                  ($mb.m_EditorClassIdentifier -like "*CourtTrapezoidMesh*") -or
                  ($mb.rawBody -match '(?m)^  localNearLeft:')
        if (-not $isTrap) { continue }

        $go = $gameObjects[$mb.gameObjectFileId]
        $tr = $goToTransform[$go.fileID]
        $objPath = Get-HierarchyPath $tr.fileID
        $parentPath = if ($tr.fatherTransformFileId -ne 0) { Get-HierarchyPath $tr.fatherTransformFileId } else { "" }
        $sibIdx = Get-SiblingIndex $tr.fileID

        # Find attached MeshFilter and MeshRenderer on the same GameObject
        $mf = $null
        $mr = $null
        $compOrder = @()
        for ($ci = 0; $ci -lt $go.componentIds.Count; $ci++) {
            $cid = $go.componentIds[$ci]
            if ($cid -eq $tr.fileID) { $compOrder += [ordered]@{ index = $ci; type = "Transform"; fileID = $cid } }
            elseif ($cid -eq $mb.fileID) { $compOrder += [ordered]@{ index = $ci; type = "CourtTrapezoidMesh"; fileID = $cid } }
            elseif ($meshFilters.ContainsKey($cid)) {
                $mf = $meshFilters[$cid]
                $compOrder += [ordered]@{ index = $ci; type = "MeshFilter"; fileID = $cid }
            }
            elseif ($meshRenderers.ContainsKey($cid)) {
                $mr = $meshRenderers[$cid]
                $compOrder += [ordered]@{ index = $ci; type = "MeshRenderer"; fileID = $cid }
            }
            else {
                $compOrder += [ordered]@{ index = $ci; type = "Other"; fileID = $cid }
            }
        }

        $b = $mb.rawBody
        $nlVec = Parse-Vec2 (Get-Prop $b "localNearLeft")
        $nrVec = Parse-Vec2 (Get-Prop $b "localNearRight")
        $frVec = Parse-Vec2 (Get-Prop $b "localFarRight")
        $flVec = Parse-Vec2 (Get-Prop $b "localFarLeft")
        $tint  = Parse-Color (Get-Prop $b "vertexTint")
        $fbMat = Resolve-AssetRef (Get-Prop $b "fallbackMaterial")
        $sortRaw = Get-Prop $b "sortingOrder"
        $sortVal = if ($null -ne $sortRaw -and $sortRaw -ne "") { [int]$sortRaw } else { $null }

        $fieldOrigins = [ordered]@{}
        $missingFields = @()

        foreach ($fn in @("localNearLeft","localNearRight","localFarRight","localFarLeft","vertexTint","fallbackMaterial","sortingOrder")) {
            $valPresent = switch ($fn) {
                "localNearLeft"    { $null -ne $nlVec }
                "localNearRight"   { $null -ne $nrVec }
                "localFarRight"    { $null -ne $frVec }
                "localFarLeft"     { $null -ne $flVec }
                "vertexTint"       { $null -ne $tint }
                "fallbackMaterial" { $null -ne $fbMat -and $null -ne $fbMat.fileID }
                "sortingOrder"     { $null -ne $sortVal }
            }
            if ($valPresent) {
                $fieldOrigins[$fn] = "scene_yaml"
            } else {
                $fieldOrigins[$fn] = "recovered"
                $missingFields += $fn
            }
        }

        if ($null -eq $mf) { $missingFields += "MeshFilter"; $fieldOrigins["MeshFilter"] = "recovered" } else { $fieldOrigins["MeshFilter"] = "scene_yaml" }
        if ($null -eq $mr) { $missingFields += "MeshRenderer"; $fieldOrigins["MeshRenderer"] = "recovered" } else { $fieldOrigins["MeshRenderer"] = "scene_yaml" }
        if ($null -eq $mr -or $mr.m_Materials.Count -eq 0) {
            $missingFields += "MeshRenderer.m_Materials"
            $fieldOrigins["MeshRenderer.m_Materials"] = "recovered"
        } else {
            $fieldOrigins["MeshRenderer.m_Materials"] = "scene_yaml"
        }

        $overallOrigin = if ($missingFields.Count -eq 0) { "scene_yaml" } else { "recovered" }

        $trapezoids += [ordered]@{
            objectId              = $objPath
            name                  = $go.name
            parentHierarchyPath   = $parentPath
            siblingIndex          = $sibIdx
            valueOrigin           = $overallOrigin
            missingOrIncompleteFields = $missingFields
            fieldOrigins          = $fieldOrigins
            fileIds               = [ordered]@{
                gameObjectFileId    = $go.fileID
                transformFileId     = $tr.fileID
                monoBehaviourFileId = $mb.fileID
                scriptFileId        = $scriptFileId
                meshFilterFileId    = if ($mf) { $mf.fileID } else { $null }
                meshRendererFileId  = if ($mr) { $mr.fileID } else { $null }
            }
            componentOrder        = $compOrder
            gameObject            = [ordered]@{
                m_Name              = $go.name
                m_IsActive          = $go.isActive
                m_Layer             = $go.layer
                m_TagString         = $go.tagString
                m_StaticEditorFlags = $go.staticFlags
                m_ObjectHideFlags   = $go.hideFlags
            }
            transform             = [ordered]@{
                m_LocalPosition             = $tr.localPosition
                m_LocalRotation             = $tr.localRotation
                m_LocalEulerAnglesHint      = $tr.localEulerAnglesHint
                m_LocalScale                = $tr.localScale
                m_ConstrainProportionsScale = $tr.constrainProportionsScale
                fatherTransformFileId       = $tr.fatherTransformFileId
                ancestorTransforms          = (Get-AncestorChain $tr.fileID)
            }
            monoBehaviour         = [ordered]@{
                m_Enabled               = $mb.m_Enabled
                m_Script                = $mb.m_Script
                m_EditorClassIdentifier = $mb.m_EditorClassIdentifier
                localNearLeft           = $nlVec
                localNearRight          = $nrVec
                localFarRight           = $frVec
                localFarLeft            = $flVec
                vertexTint              = $tint
                fallbackMaterial        = $fbMat
                sortingOrder            = $sortVal
            }
            meshFilter            = $mf
            meshRenderer          = $mr
        }
    }

    # Sort trapezoids deterministically by hierarchy order if under Court, else objectId
    $orderMap = @{
        "Court/Generated/CourtFloor"             = 0
        "Court/Generated/FrontZoneFloor"         = 1
        "Court/Generated/NearSideLine/Shadow"    = 2
        "Court/Generated/FarSideLine/Shadow"     = 3
        "Court/Generated/LeftEndLine/Shadow"     = 4
        "Court/Generated/RightEndLine/Shadow"    = 5
        "Court/Generated/LeftAttackLine/Shadow"  = 6
        "Court/Generated/RightAttackLine/Shadow" = 7
        "Court/Generated/CentreLine/Shadow"      = 8
    }
    $trapezoids = @($trapezoids | Sort-Object {
        if ($orderMap.ContainsKey($_.objectId)) { $orderMap[$_.objectId] } else { 999 }
    }, { $_.objectId })

    $ebsInfo = if ($buildIndexByPath.ContainsKey($relScenePath)) { $buildIndexByPath[$relScenePath] } else { $null }

    return [ordered]@{
        sceneName               = [System.IO.Path]::GetFileNameWithoutExtension($relScenePath)
        assetPath               = $relScenePath
        isDedicatedTargetScene  = $isTargetDedicatedScene
        buildSettings           = $ebsInfo
        fileSizeBytes           = $sizeBytes
        sha256                  = $sha256
        embeddedMonoScripts     = $embeddedMonoScripts
        courtTrapezoidMeshCount = $trapezoids.Count
        court                   = $courtSection
        courtTrapezoidMeshes    = $trapezoids
    }
}

$targetScenes = @(
    "Assets/Scenes/GameplayStage.unity",
    "Assets/Scenes/TutorialStage1.unity",
    "Assets/Scenes/TutorialStage2.unity",
    "Assets/Scenes/TutorialStage3.unity"
)

$extractedScenes = @()
foreach ($sp in $targetScenes) {
    Write-Host "Extracting target scene: $sp ..."
    $extractedScenes += (Extract-SceneData $sp $true)
}

Write-Host "Extracting reference scene: Assets/Resources/New Scene.unity ..."
$refScene = Extract-SceneData "Assets/Resources/New Scene.unity" $false

# Compute cross-scene summary & diff verification across the 4 dedicated target scenes
$totalTraps = 0
$totalRecovered = 0
foreach ($sc in $extractedScenes) {
    $totalTraps += $sc.courtTrapezoidMeshCount
    foreach ($t in $sc.courtTrapezoidMeshes) {
        if ($t.valueOrigin -ne "scene_yaml") { $totalRecovered++ }
    }
}

$masterObj = [ordered]@{
    schemaVersion          = "1.0.0"
    extractedAtUtc         = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    projectRoot            = ($projRoot -replace '\\','/')
    backupDirectory        = ($backupRoot -replace '\\','/')
    summary                = [ordered]@{
        targetSceneCount               = $extractedScenes.Count
        totalCourtTrapezoidMeshes      = $totalTraps
        recoveredObjectCount           = $totalRecovered
        allTargetObjects100PercentYaml = ($totalTraps -eq 36 -and $totalRecovered -eq 0)
    }
    targetScenes           = $extractedScenes
    referenceTemplateScene = $refScene
}

$jsonText = $masterObj | ConvertTo-Json -Depth 25
[System.IO.File]::WriteAllText($outJson, $jsonText, [System.Text.UTF8Encoding]::new($false))
Write-Host ("Saved master extraction JSON ({0} bytes) to: {1}" -f ([System.IO.FileInfo]$outJson).Length, $outJson)
