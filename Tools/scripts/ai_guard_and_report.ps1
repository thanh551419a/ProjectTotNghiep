param(
    [ValidateSet("core_guard", "anti_patchwork_lint", "check_loaded", "mark_loaded", "reset_session")]
    [string]$Action = "core_guard",
    [string]$AgentName = "",
    [string[]]$ChangedFiles = @()
)

$ErrorActionPreference = "Stop"
$Root = "Y:\Learn\ProjectTotNghiep"
$SessionFile = Join-Path $Root "report\session\loaded_agents.json"

switch ($Action) {
    "core_guard" {
        $myGameDir = Join-Path $Root "core-os-lib"
        if (Test-Path (Join-Path $myGameDir ".git")) {
            $diff = git -c safe.directory=* -C $myGameDir status --porcelain -- Source/
            if ($diff) {
                Write-Output "[CORE_GUARD] FAIL: Unauthorized changes in core-os-lib/Source/:"
                Write-Output $diff
                exit 1
            }
            Write-Output "[CORE_GUARD] Checked core-os-lib/Source/ status (0 modified files)."
        }
        Write-Output "[CORE_GUARD] PASS"
    }
    "anti_patchwork_lint" {
        $violations = @()
        foreach ($relPath in $ChangedFiles) {
            $full = Join-Path $Root $relPath
            if (!(Test-Path $full) -or ($full -notlike "*.cs")) { continue }
            $lines = Get-Content $full
            for ($i = 0; $i -lt $lines.Count; $i++) {
                $line = $lines[$i]
                if ($relPath -notlike "*SimulationEntityReader.cs" -and $relPath -notlike "*CameraFollow.cs" -and $relPath -notlike "*CourtLineRenderer.cs" -and $relPath -notlike "*NetView.cs" -and $relPath -notlike "*BallShadowView.cs") {
                    if ($line -match "transform\.(position|localScale)\s*=") {
                        $violations += "${relPath}:$($i+1) Direct Transform write outside SimulationEntityReader"
                    }
                }
            }
        }
        if ($violations.Count -gt 0) {
            $violations | ForEach-Object { Write-Output "[LINT_FLAG] $_" }
            exit 1
        }
        Write-Output "[ANTI_PATCHWORK_LINT] PASS (0 flags)"
    }
    "check_loaded" {
        if (!(Test-Path $SessionFile)) { Write-Output "NOT_LOADED"; exit 0 }
        $json = Get-Content $SessionFile -Raw | ConvertFrom-Json
        if ($json.loadedAgents.PSObject.Properties.Name -contains $AgentName) {
            Write-Output "ALREADY_LOADED"
        } else {
            Write-Output "NOT_LOADED"
        }
    }
    "mark_loaded" {
        $dir = Split-Path $SessionFile -Parent
        if (!(Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
        $json = if (Test-Path $SessionFile) { Get-Content $SessionFile -Raw | ConvertFrom-Json } else { [pscustomobject]@{ sessionId = (Get-Date -Format "yyyyMMdd_HHmmss"); loadedAgents = [pscustomobject]@{} } }
        $docPath = Join-Path $Root "docs\AgentPackets\$AgentName\AGENT_DOC.md"
        $hash = if (Test-Path $docPath) { (Get-FileHash $docPath -Algorithm SHA256).Hash.Substring(0, 12) } else { "NONE" }
        $json.loadedAgents | Add-Member -NotePropertyName $AgentName -NotePropertyValue ([pscustomobject]@{
            loadedAt = (Get-Date -Format "yyyy-MM-dd HH:mm:ss")
            docHash  = $hash
        }) -Force
        $json | ConvertTo-Json -Depth 5 | Set-Content $SessionFile -Encoding UTF8
        Write-Output "MARKED_LOADED:$AgentName ($hash)"
    }
    "reset_session" {
        $obj = [pscustomobject]@{
            sessionId = (Get-Date -Format "yyyyMMdd_HHmmss")
            loadedAgents = [pscustomobject]@{}
        }
        $obj | ConvertTo-Json -Depth 5 | Set-Content $SessionFile -Encoding UTF8
        Write-Output "SESSION_RESET"
    }
}
