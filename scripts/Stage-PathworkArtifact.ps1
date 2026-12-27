<#
.SYNOPSIS
Verify a pinned Pathwork Windows x64 release archive and stage only the files
that PalCalc redistributes. Returns its directory and exact native DLL hash.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $ArtifactZip,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string] $ExpectedSha256,
    [Parameter(Mandatory)][string] $Destination
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$zipPath = (Resolve-Path -LiteralPath $ArtifactZip).Path
$destinationPath = [System.IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $destinationPath) {
    throw "Stage into a new directory: $destinationPath already exists."
}
$actual = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash
if ($actual -ne $ExpectedSha256) {
    throw "Pathwork archive SHA-256 mismatch; expected $ExpectedSha256, got $actual."
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $files = @('palcalc_solver.dll', 'LICENSE-APACHE.txt', 'LICENSE-MIT.txt',
        'THIRD-PARTY-NOTICES.txt', 'RUST-LIBRARY-COPYRIGHT.html')
    $manifestName = 'release-manifest.json'
    # Accept only a single root entry for each selected name; never extract
    # caller-controlled paths or the rest of the ZIP.
    function Get-UniqueEntry([string] $name) {
        $matches = @($archive.Entries | Where-Object { $_.FullName -ceq $name })
        if ($matches.Count -ne 1) { throw "Expected exactly one archive entry: $name" }
        $matches[0]
    }
    $manifestEntry = Get-UniqueEntry $manifestName
    $reader = [System.IO.StreamReader]::new($manifestEntry.Open())
    try {
        $manifest = $reader.ReadToEnd() | ConvertFrom-Json
    } finally {
        $reader.Dispose()
    }

    if ($manifest.schemaVersion -ne 1 -or $manifest.abiVersion -ne 1 -or
        $manifest.target -cne 'x86_64-pc-windows-msvc' -or
        [string]::IsNullOrWhiteSpace($manifest.releaseVersion) -or
        [string]::IsNullOrWhiteSpace($manifest.gameData.version) -or
        [string]::IsNullOrWhiteSpace($manifest.gameData.fingerprint)) {
        throw 'Pathwork release manifest does not describe a supported Windows x64 ABI 1 bundle.'
    }
    foreach ($name in $files) {
        $entry = Get-UniqueEntry $name
        $declared = $manifest.files.PSObject.Properties[$name]
        if ($null -eq $declared -or $declared.Value.sha256 -notmatch '^[0-9a-fA-F]{64}$' -or
            $declared.Value.size -ne $entry.Length -or $entry.Length -le 0) {
            throw "Invalid or missing manifest identity for $name."
        }
        $stream = $entry.Open()
        try {
            $hash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash
        } finally {
            $stream.Dispose()
        }
        if ($hash -ne $declared.Value.sha256) { throw "Manifest SHA-256 mismatch for $name." }
    }

    # All selected entries have been checked before writing anything. The
    # destination must be fresh, so missing or corrupt assets cannot leave an
    # old native library in the new release output.
    New-Item -ItemType Directory -Path $destinationPath | Out-Null
    foreach ($name in ($files + $manifestName)) {
        $entry = Get-UniqueEntry $name
        [System.IO.Compression.ZipFileExtensions]::ExtractToFile(
            $entry, (Join-Path $destinationPath $name), $false)
    }
    [pscustomobject]@{
        Directory = $destinationPath
        DllSha256 = $manifest.files.'palcalc_solver.dll'.sha256
        ReleaseVersion = $manifest.releaseVersion
        DataVersion = $manifest.gameData.version
        DataFingerprint = $manifest.gameData.fingerprint
    }
} finally {
    $archive.Dispose()
}
