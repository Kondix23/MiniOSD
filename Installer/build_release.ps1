# Builds the custom-branded offline all-in-one installer MiniOSD-Setup-<version>.exe,
# the friend-friendly installer ZIP, the portable ZIP archive, and SHA256SUMS-<version>.txt inside dist\.
[CmdletBinding()]
param(
    [switch]$SkipDownload
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
$version = "1.3.0"

$root = Split-Path -Parent $PSScriptRoot
$csprojPath = Join-Path $root "MiniOSD.csproj"
$staging = Join-Path $root "dist\staging"
$setupStaging = Join-Path $root "dist\setup_staging"
$dist = Join-Path $root "dist"
$licensesDir = Join-Path $root "licenses"
$presentMonSource = Join-Path $root "publish\PresentMon.exe"
$pawnIoSource = Join-Path $PSScriptRoot "deps\PawnIO_setup.exe"
$thirdPartyNotices = Join-Path $root "THIRD-PARTY-NOTICES.md"

# 0. Verify version consistency across csproj and this script
[xml]$csprojXml = Get-Content -LiteralPath $csprojPath -Raw
$csprojVersion = ($csprojXml.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ } | Select-Object -First 1)
if ($csprojVersion -ne $version) {
    throw "Version mismatch: MiniOSD.csproj has '$csprojVersion', build_release.ps1 has '$version'."
}

# 1. Fetch (if missing) and verify SHA-256 + Authenticode signatures of external binaries
$getDepsScript = Join-Path $PSScriptRoot "Get-Dependencies.ps1"
if ($SkipDownload) {
    & $getDepsScript -ForceCheckOnly
}
else {
    & $getDepsScript
}

foreach ($requiredPath in @($presentMonSource, $pawnIoSource, $thirdPartyNotices, $licensesDir, (Join-Path $licensesDir "GPL-2.0.txt"), (Join-Path $root "LICENSE"))) {
    if (-not (Test-Path -LiteralPath $requiredPath)) {
        throw "Missing required input: $requiredPath"
    }
}

foreach ($dir in @($staging, $setupStaging)) {
    if (Test-Path -LiteralPath $dir) {
        Remove-Item -Recurse -Force -LiteralPath $dir
    }
}
New-Item -ItemType Directory -Path (Join-Path $staging "licenses") -Force | Out-Null
New-Item -ItemType Directory -Path $setupStaging -Force | Out-Null

if (-not (Test-Path -LiteralPath $dist)) {
    New-Item -ItemType Directory -Path $dist -Force | Out-Null
}

try {
    # 2. Build custom-branded MiniOSD offline setup (single self-contained exe with embedded payload)
    #    Contains: .NET 10 Desktop Runtime, MiniOSD app + custom WPF Setup/Uninstall UI,
    #    Intel PresentMon 2.6.1, PawnIO 2.2.0, docs, and all licenses (zero double runtime!).
    Write-Host "Publishing custom branded MiniOSD-Setup-$version.exe (self-contained + embedded offline payload)..."
    dotnet publish $csprojPath `
        -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:EnableCompressionInSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EmbedInstallerPayload=true `
        -p:DebugType=none -p:DebugSymbols=false `
        -o $setupStaging

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish (setup) failed with exit code $LASTEXITCODE."
    }

    $setupBuiltExe = Join-Path $setupStaging "MiniOSD.exe"
    $setupExeVersion = (Get-Item -LiteralPath $setupBuiltExe).VersionInfo.FileVersion
    if ($setupExeVersion -ne "$version.0") {
        throw "Published setup FileVersion mismatch: expected '$version.0', got '$setupExeVersion'."
    }

    $setupPath = Join-Path $dist "MiniOSD-Setup-$version.exe"
    Copy-Item -LiteralPath $setupBuiltExe -Destination $setupPath -Force

    # 3. Publish clean standalone portable MiniOSD.exe (NO embedded PawnIO_setup.exe or GPL-2.0.txt)
    Write-Host "Publishing portable MiniOSD $version (self-contained win-x64 single-file)..."
    dotnet publish $csprojPath `
        -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EmbedInstallerPayload=false `
        -p:DebugType=none -p:DebugSymbols=false `
        -o $staging

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish (portable) failed with exit code $LASTEXITCODE."
    }

    $stagedExe = Join-Path $staging "MiniOSD.exe"
    $exeVersion = (Get-Item -LiteralPath $stagedExe).VersionInfo.FileVersion
    if ($exeVersion -ne "$version.0") {
        throw "Published portable MiniOSD.exe FileVersion mismatch: expected '$version.0', got '$exeVersion'."
    }

    # 4. Stage PresentMon.exe, docs, and app-only third-party license notices for portable ZIP
    Copy-Item -LiteralPath $presentMonSource -Destination (Join-Path $staging "PresentMon.exe") -Force
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "CZYTAJ_TO.txt") -Destination (Join-Path $staging "CZYTAJ_TO.txt") -Force
    Copy-Item -LiteralPath $thirdPartyNotices -Destination (Join-Path $staging "THIRD-PARTY-NOTICES.md") -Force
    Copy-Item -LiteralPath (Join-Path $root "LICENSE") -Destination (Join-Path $staging "licenses\MiniOSD-LICENSE.txt") -Force

    Get-ChildItem -LiteralPath $licensesDir -Filter "*.txt" -File |
        Where-Object { $_.Name -ne "GPL-2.0.txt" } |
        ForEach-Object {
            Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $staging "licenses\$($_.Name)") -Force
        }

    foreach ($forbidden in @("settings.json", "settings.json.tmp", "PawnIO_setup.exe", "MiniOSD.pdb", "licenses\GPL-2.0.txt")) {
        $badPath = Join-Path $staging $forbidden
        if (Test-Path -LiteralPath $badPath) {
            throw "Forbidden file found in staging directory: $badPath"
        }
    }

    # 5. Create portable ZIP package
    $zipPath = Join-Path $dist "MiniOSD-$version-win-x64-portable.zip"
    if (Test-Path -LiteralPath $zipPath) {
        Remove-Item -Force -LiteralPath $zipPath
    }
    Write-Host "Creating portable ZIP archive..."
    Compress-Archive -Path (Join-Path $staging "*") -DestinationPath $zipPath -CompressionLevel Optimal

    # 6. Create friend-friendly installer ZIP (MiniOSD-Setup-<version>.exe + START.txt)
    $installerZipPath = Join-Path $dist "MiniOSD-$version-win-x64.zip"
    if (Test-Path -LiteralPath $installerZipPath) {
        Remove-Item -Force -LiteralPath $installerZipPath
    }
    $installerZipStage = Join-Path $dist "installer_zip_staging"
    if (Test-Path -LiteralPath $installerZipStage) {
        Remove-Item -Recurse -Force -LiteralPath $installerZipStage
    }
    New-Item -ItemType Directory -Path $installerZipStage -Force | Out-Null
    try {
        Copy-Item -LiteralPath $setupPath -Destination (Join-Path $installerZipStage (Split-Path -Leaf $setupPath)) -Force
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot "START.txt") -Destination (Join-Path $installerZipStage "START.txt") -Force
        Write-Host "Creating friend-friendly installer ZIP..."
        Compress-Archive -Path (Join-Path $installerZipStage "*") -DestinationPath $installerZipPath -CompressionLevel NoCompression
    }
    finally {
        if (Test-Path -LiteralPath $installerZipStage) {
            Remove-Item -Recurse -Force -LiteralPath $installerZipStage
        }
    }

    # 7. Verify release artifacts (including ZIP cleanliness) and generate SHA256SUMS file
    foreach ($artifact in @($setupPath, $installerZipPath, $zipPath)) {
        if (-not (Test-Path -LiteralPath $artifact)) {
            throw "Expected release artifact was not created: $artifact"
        }
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        $badEntries = $zip.Entries | Where-Object {
            $_.FullName -match '(^|[\\/])(settings\.json(\.tmp)?|PawnIO_setup\.exe|GPL-2\.0\.txt|.*\.pdb)$'
        }
        if ($badEntries) {
            throw "Forbidden entries found inside portable ZIP: $(($badEntries.FullName) -join ', ')"
        }
    }
    finally {
        $zip.Dispose()
    }

    $sumsPath = Join-Path $dist "SHA256SUMS-$version.txt"
    $sumLines = @($setupPath, $installerZipPath, $zipPath) | ForEach-Object {
        $hash = (Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $(Split-Path -Leaf $_)"
    }
    Set-Content -LiteralPath $sumsPath -Value $sumLines -Encoding ASCII
}
finally {
    foreach ($dir in @($staging, $setupStaging)) {
        if (Test-Path -LiteralPath $dir) {
            Remove-Item -Recurse -Force -LiteralPath $dir
        }
    }
}

Write-Host ""
Write-Host "Release $version built successfully:"
Get-Item -LiteralPath @($setupPath, $installerZipPath, $zipPath, $sumsPath) | Format-Table Name, Length, LastWriteTime -AutoSize
Get-Content -LiteralPath $sumsPath
