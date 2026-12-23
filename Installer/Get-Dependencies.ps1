# Downloads and verifies external signed binaries required to build MiniOSD releases.
# Never overwrites an existing file that fails SHA-256 verification.
[CmdletBinding()]
param(
    [switch]$ForceCheckOnly,
    [string]$PresentMonPath,
    [string]$PawnIoPath
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

$root = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($PresentMonPath)) {
    $PresentMonPath = Join-Path $root "publish\PresentMon.exe"
}
if ([string]::IsNullOrWhiteSpace($PawnIoPath)) {
    $PawnIoPath = Join-Path $PSScriptRoot "deps\PawnIO_setup.exe"
}

$dependencies = @(
    @{
        Name          = "Intel PresentMon 2.6.1"
        Url           = "https://github.com/GameTechDev/PresentMon/releases/download/v2.6.1/PresentMon-2.6.1-x64.exe"
        Path          = $PresentMonPath
        Sha256        = "809C339627136CB618B1C702A330045614D90BED42A9A4C74F0D817D8142845A"
        SignerCn      = "Intel Corporation"
        SignerCnRegex = "(^|,\s*)CN=Intel Corporation(,|$)"
    },
    @{
        Name          = "PawnIO Setup 2.2.0"
        Url           = "https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe"
        Path          = $PawnIoPath
        Sha256        = "1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032"
        SignerCn      = "namazso.eu"
        SignerCnRegex = "(^|,\s*)CN=namazso\.eu(,|$)"
    }
)

function Assert-FileIntegrity {
    param(
        [string]$FilePath,
        [hashtable]$Dep,
        [switch]$RefuseOverwrite
    )

    if (-not (Test-Path -LiteralPath $FilePath)) {
        throw "Missing $($Dep.Name): $FilePath"
    }

    $actualHash = (Get-FileHash -LiteralPath $FilePath -Algorithm SHA256).Hash
    if ($actualHash -ne $Dep.Sha256) {
        $suffix = if ($RefuseOverwrite) { " Refusing to overwrite or continue." } else { "" }
        throw "$($Dep.Name) SHA-256 mismatch at $FilePath. Expected: $($Dep.Sha256), Actual: $actualHash.$suffix"
    }

    $sig = Get-AuthenticodeSignature -LiteralPath $FilePath
    if ($sig.Status -ne "Valid") {
        throw "$($Dep.Name) Authenticode signature is not valid ($($sig.Status)): $FilePath"
    }

    $subject = $sig.SignerCertificate.Subject
    if ($subject -notmatch $Dep.SignerCnRegex) {
        throw "$($Dep.Name) signer mismatch. Expected CN='$($Dep.SignerCn)', got '$subject'."
    }
}

foreach ($dep in $dependencies) {
    if (Test-Path -LiteralPath $dep.Path) {
        Assert-FileIntegrity -FilePath $dep.Path -Dep $dep -RefuseOverwrite
        Write-Host "[OK] $($dep.Name) verified (SHA-256 + CN=$($dep.SignerCn))"
        continue
    }

    if ($ForceCheckOnly) {
        throw "Missing $($dep.Name) at $($dep.Path) (run Installer\Get-Dependencies.ps1 without -ForceCheckOnly to download)."
    }

    $parentDir = Split-Path -Parent $dep.Path
    if (-not (Test-Path -LiteralPath $parentDir)) {
        New-Item -ItemType Directory -Path $parentDir -Force | Out-Null
    }

    $tempPath = "$($dep.Path).download"
    if (Test-Path -LiteralPath $tempPath) {
        Remove-Item -LiteralPath $tempPath -Force
    }

    Write-Host "Downloading $($dep.Name) from $($dep.Url)..."
    try {
        Invoke-WebRequest -Uri $dep.Url -OutFile $tempPath -UseBasicParsing
        Assert-FileIntegrity -FilePath $tempPath -Dep $dep
        Move-Item -LiteralPath $tempPath -Destination $dep.Path
        Write-Host "[OK] Downloaded and verified $($dep.Name) -> $($dep.Path)"
    }
    finally {
        if (Test-Path -LiteralPath $tempPath) {
            Remove-Item -LiteralPath $tempPath -Force
        }
    }
}
