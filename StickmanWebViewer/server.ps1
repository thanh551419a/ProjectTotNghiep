$ErrorActionPreference = "Stop"
$port = 8765
$webDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$spritesDir = [System.IO.Path]::GetFullPath((Join-Path $webDir "..\StickmanAssets_Preview"))
$cmdFile = Join-Path $webDir "live_cmd.json"
$stateFile = Join-Path $webDir "live_state.json"
$rigFile = Join-Path $webDir "rig_project.json"

function Get-FileMtimeMs([string]$fp) {
    if (Test-Path $fp) {
        $fi = Get-Item $fp
        return [Math]::Round(($fi.LastWriteTimeUtc - [datetime]"1970-01-01T00:00:00Z").TotalMilliseconds)
    }
    return 0
}

$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$port/")
$listener.Prefixes.Add("http://127.0.0.1:$port/")
$listener.Start()
Write-Host "Stickman Interactive Rig & Frame Studio listening on http://localhost:$port/"

try {
    while ($listener.IsListening) {
        $ctx = $listener.GetContext()
        $req = $ctx.Request
        $res = $ctx.Response
        $res.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0"
        $res.Headers["Pragma"] = "no-cache"
        $res.Headers["Access-Control-Allow-Origin"] = "*"
        $res.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS"
        $res.Headers["Access-Control-Allow-Headers"] = "Content-Type"

        if ($req.HttpMethod -eq "OPTIONS") {
            $res.StatusCode = 200
            $res.OutputStream.Close()
            continue
        }

        $path = $req.Url.AbsolutePath
        try {
            if ($req.HttpMethod -eq "POST" -and $path -eq "/api/client-state") {
                $reader = New-Object System.IO.StreamReader($req.InputStream, [System.Text.Encoding]::UTF8)
                $body = $reader.ReadToEnd()
                $reader.Close()
                [System.IO.File]::WriteAllText($stateFile, $body, [System.Text.Encoding]::UTF8)
                $ok = [System.Text.Encoding]::UTF8.GetBytes('{"ok":true}')
                $res.ContentType = "application/json; charset=utf-8"
                $res.ContentLength64 = $ok.Length
                $res.OutputStream.Write($ok, 0, $ok.Length)
            }
            elseif ($req.HttpMethod -eq "GET" -and $path -eq "/api/rig") {
                $rigMtime = Get-FileMtimeMs $rigFile
                $rigObj = $null
                if (Test-Path $rigFile) {
                    $rigRaw = [System.IO.File]::ReadAllText($rigFile, [System.Text.Encoding]::UTF8)
                    $rigObj = $rigRaw | ConvertFrom-Json
                }
                $remoteCmd = $null
                if (Test-Path $cmdFile) {
                    try {
                        $cmdRaw = [System.IO.File]::ReadAllText($cmdFile, [System.Text.Encoding]::UTF8)
                        if ($cmdRaw.Trim().Length -gt 0) {
                            $remoteCmd = $cmdRaw | ConvertFrom-Json
                        }
                    } catch {}
                }
                $payload = [ordered]@{
                    rigMtime = $rigMtime
                    spritesDir = $spritesDir
                    project = $rigObj
                    remoteCmd = $remoteCmd
                }
                $json = ($payload | ConvertTo-Json -Depth 10)
                $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
                $res.ContentType = "application/json; charset=utf-8"
                $res.ContentLength64 = $bytes.Length
                $res.OutputStream.Write($bytes, 0, $bytes.Length)
            }
            elseif ($req.HttpMethod -eq "POST" -and $path -eq "/api/save-rig") {
                $reader = New-Object System.IO.StreamReader($req.InputStream, [System.Text.Encoding]::UTF8)
                $body = $reader.ReadToEnd()
                $reader.Close()

                $parsed = $body | ConvertFrom-Json
                $savedFiles = @()

                if ($null -ne $parsed.project) {
                    $projJson = ($parsed.project | ConvertTo-Json -Depth 10)
                    [System.IO.File]::WriteAllText($rigFile, $projJson, [System.Text.Encoding]::UTF8)
                    $savedFiles += "rig_project.json"
                }

                if ($null -ne $parsed.pngExports) {
                    if (-not (Test-Path $spritesDir)) {
                        New-Item -ItemType Directory -Path $spritesDir -Force | Out-Null
                    }
                    foreach ($exp in $parsed.pngExports) {
                        $safeName = [System.IO.Path]::GetFileName([string]$exp.file)
                        if ($safeName.ToLower().EndsWith(".png") -and $exp.base64) {
                            $b64 = [string]$exp.base64
                            if ($b64.Contains(",")) {
                                $b64 = $b64.Substring($b64.IndexOf(",") + 1)
                            }
                            $imgBytes = [System.Convert]::FromBase64String($b64)
                            $outPath = Join-Path $spritesDir $safeName
                            [System.IO.File]::WriteAllBytes($outPath, $imgBytes)
                            $savedFiles += $safeName
                        }
                    }
                }

                $newMtime = Get-FileMtimeMs $rigFile
                $respObj = [ordered]@{ ok = $true; rigMtime = $newMtime; savedFiles = $savedFiles }
                $respBytes = [System.Text.Encoding]::UTF8.GetBytes(($respObj | ConvertTo-Json -Depth 4))
                $res.ContentType = "application/json; charset=utf-8"
                $res.ContentLength64 = $respBytes.Length
                $res.OutputStream.Write($respBytes, 0, $respBytes.Length)
            }
            elseif ($path.StartsWith("/sprites/")) {
                $fname = [System.IO.Path]::GetFileName([System.Uri]::UnescapeDataString($path.Substring(9)))
                $fp = Join-Path $spritesDir $fname
                if ((Test-Path $fp) -and $fname.ToLower().EndsWith(".png")) {
                    $bytes = [System.IO.File]::ReadAllBytes($fp)
                    $res.ContentType = "image/png"
                    $res.ContentLength64 = $bytes.Length
                    $res.OutputStream.Write($bytes, 0, $bytes.Length)
                }
                else {
                    $res.StatusCode = 404
                }
            }
            elseif ($path -eq "/" -or $path -eq "/index.html") {
                $indexPath = Join-Path $webDir "index.html"
                $bytes = [System.IO.File]::ReadAllBytes($indexPath)
                $res.ContentType = "text/html; charset=utf-8"
                $res.ContentLength64 = $bytes.Length
                $res.OutputStream.Write($bytes, 0, $bytes.Length)
            }
            else {
                $res.StatusCode = 404
            }
        }
        catch {
            $errMsg = $_.Exception.Message
            $errBytes = [System.Text.Encoding]::UTF8.GetBytes((@{ ok = $false; error = $errMsg } | ConvertTo-Json))
            $res.StatusCode = 500
            $res.ContentType = "application/json; charset=utf-8"
            $res.ContentLength64 = $errBytes.Length
            $res.OutputStream.Write($errBytes, 0, $errBytes.Length)
        }
        finally {
            $res.OutputStream.Close()
        }
    }
}
finally {
    $listener.Stop()
}
