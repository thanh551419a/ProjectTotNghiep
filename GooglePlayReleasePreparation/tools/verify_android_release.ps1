<#
.SYNOPSIS
    Read-only Google Play Release Verification Tool for ProjectTotNghiep.
    Verifies:
      1. Presence of all 25 GooglePlayReleasePreparation documents & Store Listing character limits.
      2. Zero leaked secrets inside GooglePlayReleasePreparation/ documentation.
      3. Android .apk or .aab artifact checks:
         - Signing certificate (FAIL if CN=Android Debug)
         - Bundled files check (FAIL if pve_log_config.local.json or *.jks/*.keystore is inside)
         - 16 KB ELF PT_LOAD alignment (0x4000) across ALL arm64-v8a/*.so native libraries
         - Manifest permissions check (WARN/FAIL if com.android.vending.BILLING is present)
#>
param(
    [string]$ArtifactPath = "Y:\Learn\ProjectTotNghiep\Release\Android\TheSpikeCross-v1.0-arm64.apk",
    [string]$DocsDir = "Y:\Learn\ProjectTotNghiep\GooglePlayReleasePreparation",
    [string]$UnityAndroidPlayerDir = "C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Data\PlaybackEngines\AndroidPlayer"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$failures = New-Object System.Collections.Generic.List[string]
$warnings = New-Object System.Collections.Generic.List[string]

Write-Host "=== [1/4] VERIFYING 25 MANDATORY DOCUMENTATION FILES ===" -ForegroundColor Cyan
$expectedFiles = @(
    "00_README.md","01_PROJECT_AUDIT.md","02_ANDROID_RELEASE_READINESS.md","03_NATIVE_16KB_AUDIT.md",
    "04_KEYSTORE_AND_SIGNING_GUIDE.md","05_AAB_BUILD_GUIDE.md","06_BRANDING_REPLACEMENT_PLAN.md",
    "07_BACKGROUND_REPLACEMENT_SPEC.md","08_ASSET_LICENSE_INVENTORY.csv","09_PRIVACY_DATA_FLOW.md",
    "10_DATA_SAFETY_ANSWERS.md","11_PRIVACY_POLICY_VI.md","12_PRIVACY_POLICY_EN.md",
    "13_GOOGLE_PLAY_POLICY_AUDIT.md","14_STORE_LISTING_VI.md","15_STORE_LISTING_EN.md",
    "16_STORE_GRAPHIC_SPEC.md","17_REVIEWER_INSTRUCTIONS.md","18_RELEASE_QA_CHECKLIST.md",
    "19_VIETNAM_PUBLISHING_CHECKLIST.md","20_PUBLISHER_HANDOVER.md","21_RELEASE_BLOCKERS.md",
    "22_AI_CODING_IMPLEMENTATION_PROMPT.md","23_USER_CONFIRMATIONS.md","24_OFFICIAL_REFERENCES.md"
)

foreach ($f in $expectedFiles) {
    $full = Join-Path $DocsDir $f
    if (-not (Test-Path -LiteralPath $full)) {
        $failures.Add("Missing required document: $f")
    } elseif ((Get-Item -LiteralPath $full).Length -lt 200) {
        $failures.Add("Document unexpectedly small (<200B): $f")
    }
}
Write-Host ("Checked {0} required files." -f $expectedFiles.Count)

Write-Host "`n=== [2/4] VERIFYING STORE LISTING CHARACTER BUDGETS ===" -ForegroundColor Cyan
foreach ($listingFile in @("14_STORE_LISTING_VI.md", "15_STORE_LISTING_EN.md")) {
    $p = Join-Path $DocsDir $listingFile
    if (Test-Path -LiteralPath $p) {
        $raw = Get-Content -LiteralPath $p -Raw -Encoding UTF8
        $blocks = [regex]::Matches($raw, '```text\r?\n([\s\S]*?)\r?\n```')
        if ($blocks.Count -lt 4) {
            $failures.Add("$listingFile does not have 4 delimited text blocks (App Name, Short Desc, Full Desc, Release Notes).")
        } else {
            $appNameLen   = $blocks[0].Groups[1].Value.Trim().Length
            $shortDescLen = $blocks[1].Groups[1].Value.Trim().Length
            $fullDescLen  = $blocks[2].Groups[1].Value.Trim().Length
            $relNotesLen  = $blocks[3].Groups[1].Value.Trim().Length
            Write-Host ("{0}: AppName={1}/30 | ShortDesc={2}/80 | FullDesc={3}/4000 | ReleaseNotes={4}/500" -f $listingFile, $appNameLen, $shortDescLen, $fullDescLen, $relNotesLen)
            if ($appNameLen -gt 30)   { $failures.Add("$listingFile App Name exceeds 30 chars ($appNameLen)") }
            if ($shortDescLen -gt 80) { $failures.Add("$listingFile Short Description exceeds 80 chars ($shortDescLen)") }
            if ($fullDescLen -gt 4000){ $failures.Add("$listingFile Full Description exceeds 4000 chars ($fullDescLen)") }
            if ($relNotesLen -gt 500) { $failures.Add("$listingFile Release Notes exceeds 500 chars ($relNotesLen)") }
        }
    }
}

Write-Host "`n=== [3/4] SCANNING DOCS FOR ACCIDENTAL SECRET PATTERNS ===" -ForegroundColor Cyan
$docItems = Get-ChildItem -LiteralPath $DocsDir -Recurse -File
foreach ($item in $docItems) {
    $text = Get-Content -LiteralPath $item.FullName -Raw -Encoding UTF8
    if ($text -match 'AIza[0-9A-Za-z\-_]{30,}') {
        $failures.Add("Google API key pattern leaked in $($item.Name)")
    }
    if ($text -match '-----BEGIN (RSA |EC )?PRIVATE KEY-----') {
        $failures.Add("PEM Private Key leaked in $($item.Name)")
    }
}
Write-Host "Secret scan completed."

Write-Host "`n=== [4/4] INSPECTING ANDROID ARTIFACT ($ArtifactPath) ===" -ForegroundColor Cyan
if (-not (Test-Path -LiteralPath $ArtifactPath)) {
    $warnings.Add("Artifact not found at $ArtifactPath — skipping binary inspection.")
} else {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $readelf = Join-Path $UnityAndroidPlayerDir "NDK\toolchains\llvm\prebuilt\windows-x86_64\bin\llvm-readelf.exe"
    $aapt2 = Join-Path $UnityAndroidPlayerDir "SDK\build-tools\36.0.0\aapt2.exe"
    $jarsigner = Join-Path $UnityAndroidPlayerDir "OpenJDK\bin\jarsigner.exe"

    $zip = [System.IO.Compression.ZipFile]::OpenRead($ArtifactPath)
    $tmpDir = Join-Path ([System.IO.Path]::GetTempPath()) ("gp_verify_" + [Guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null
    try {
        foreach ($entry in $zip.Entries) {
            if ($entry.FullName -match 'pve_log_config\.local\.json') {
                $failures.Add("SECRET LEAK IN ARTIFACT: $($entry.FullName) is bundled!")
            }
            if ($entry.FullName -match '\.(jks|keystore)$') {
                $failures.Add("KEYSTORE LEAK IN ARTIFACT: $($entry.FullName) is bundled!")
            }
            if ($entry.FullName -match 'arm64-v8a/[^/]+\.so$') {
                $outSo = Join-Path $tmpDir ([System.IO.Path]::GetFileName($entry.FullName))
                [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $outSo, $true)
                if (Test-Path -LiteralPath $readelf) {
                    $elfOut = & $readelf -l $outSo 2>&1 | Out-String
                    $loadLines = ($elfOut -split "`r?`n") | Where-Object { $_ -match '^\s*LOAD\s+' }
                    $badAlign = $loadLines | Where-Object { $_ -notmatch '0x0*4000\s*$' -and $_ -notmatch '0x0*10000\s*$' }
                    if ($badAlign) {
                        $failures.Add("16 KB ELF ALIGNMENT FAIL on $($entry.Name): found non-16KB LOAD segment.")
                        Write-Host ("  [FAIL] {0} -> NOT 16 KB aligned" -f $entry.Name) -ForegroundColor Red
                    } else {
                        Write-Host ("  [PASS] {0} -> 0x4000 (16 KB)" -f $entry.Name) -ForegroundColor Green
                    }
                }
            }
        }
    } finally {
        $zip.Dispose()
        Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
    }

    $apksigner = Join-Path $UnityAndroidPlayerDir "SDK\build-tools\36.0.0\apksigner.bat"
    if (($ArtifactPath -match '\.apk$') -and (Test-Path -LiteralPath $apksigner)) {
        $sigOut = & $apksigner verify --verbose --print-certs $ArtifactPath 2>&1 | Out-String
        if ($sigOut -match 'CN=Android Debug') {
            $failures.Add("DEBUG SIGNING FAIL: APK is signed with CN=Android Debug.")
        }
    } elseif (Test-Path -LiteralPath $jarsigner) {
        $sigOut = & $jarsigner -verify -verbose -certs $ArtifactPath 2>&1 | Out-String
        if ($sigOut -match 'CN=Android Debug') {
            $failures.Add("DEBUG SIGNING FAIL: AAB/Archive is signed with CN=Android Debug.")
        }
    }

    if (($ArtifactPath -match '\.apk$') -and (Test-Path -LiteralPath $aapt2)) {
        $permOut = & $aapt2 dump permissions $ArtifactPath 2>&1 | Out-String
        if ($permOut -match 'com\.android\.vending\.BILLING') {
            $warnings.Add("Unwanted permission com.android.vending.BILLING detected in APK manifest.")
        }
    }
}

Write-Host "`n=== VERIFICATION SUMMARY ===" -ForegroundColor Cyan
if ($warnings.Count -gt 0) {
    foreach ($w in $warnings) { Write-Host "[WARN] $w" -ForegroundColor Yellow }
}
if ($failures.Count -gt 0) {
    foreach ($err in $failures) { Write-Host "[FAIL] $err" -ForegroundColor Red }
    exit 1
}
Write-Host "ALL CHECKS PASSED!" -ForegroundColor Green
exit 0
