# Standalone staging regression, no real native binary or Pester required.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$stage = Join-Path $PSScriptRoot 'Stage-PathworkArtifact.ps1'
$root = Join-Path ([System.IO.Path]::GetTempPath()) ("palcalc-pathwork-stage-test-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null

function New-Fixture([string] $name, [switch] $BadHash, [switch] $MissingNotice, [switch] $DuplicateDll, [int] $Abi = 1) {
    $path = Join-Path $root "$name.zip"
    $archive = [System.IO.Compression.ZipFile]::Open($path, 'Create')
    $manifest = @{
        schemaVersion = 1
        releaseVersion = 'test-fixture'
        abiVersion = $Abi
        target = 'x86_64-pc-windows-msvc'
        gameData = @{version = 'test'; fingerprint = '0123456789abcdef'}
        files = @{}
    }
    function Add-Entry([string] $fileName, [byte[]] $bytes) {
        $entryStream = $archive.CreateEntry($fileName).Open()
        try { $entryStream.Write($bytes, 0, $bytes.Length) }
        finally { $entryStream.Dispose() }
    }
    try {
        foreach ($file in @('palcalc_solver.dll', 'LICENSE-APACHE.txt', 'LICENSE-MIT.txt', 'THIRD-PARTY-NOTICES.txt', 'RUST-LIBRARY-COPYRIGHT.html')) {
            $bytes = [System.Text.Encoding]::UTF8.GetBytes("fixture:$file")
            $hash = [System.Security.Cryptography.SHA256]::Create()
            try { $hex = [System.BitConverter]::ToString($hash.ComputeHash($bytes)).Replace('-', '') }
            finally { $hash.Dispose() }
            if ($BadHash -and $file -eq 'palcalc_solver.dll') { $hex = '0' * 64 }
            $manifest.files[$file] = @{sha256 = $hex;size = $bytes.Length}
            if (-not ($MissingNotice -and $file -eq 'LICENSE-MIT.txt')) {
                Add-Entry $file $bytes
            }
            if ($DuplicateDll -and $file -eq 'palcalc_solver.dll') {
                Add-Entry $file $bytes
            }
        }
        # No arbitrary extras, including path-like entries, should be staged.
        Add-Entry '../not-staged.txt' ([byte[]](1, 2, 3))
        Add-Entry 'release-manifest.json' ([System.Text.Encoding]::UTF8.GetBytes(($manifest | ConvertTo-Json -Depth 6)))
    } finally {
        $archive.Dispose()
    }
    $path
}
function Stage([string] $path, [string] $destination, [string] $hash = '') {
    if (-not $hash) { $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
    & $stage -ArtifactZip $path -ExpectedSha256 $hash -Destination (Join-Path $root $destination)
}
function Expect-Rejection([scriptblock] $action, [string] $message) {
    try { & $action | Out-Null }
    catch {
        if ($_.Exception.Message -notlike "*$message*") { throw }
        return
    }
    throw "Expected rejection: $message"
}

try {
    $good = New-Fixture 'good'
    $artifact = Stage $good 'staged'
    if (@(Get-ChildItem -LiteralPath $artifact.Directory -File).Count -ne 6 -or
        (Test-Path -LiteralPath (Join-Path $root 'not-staged.txt')) -or
        $artifact.ReleaseVersion -ne 'test-fixture' -or
        (Get-FileHash -LiteralPath (Join-Path $artifact.Directory 'palcalc_solver.dll')).Hash -ne $artifact.DllSha256) {
        throw 'Unexpected staging output.'
    }
    Expect-Rejection { Stage $good 'bad-outer' ('0' * 64) } 'archive SHA-256 mismatch'
    $badInner = New-Fixture 'bad-inner' -BadHash
    Expect-Rejection { Stage $badInner 'bad-inner-out' } 'Manifest SHA-256 mismatch'
    $missing = New-Fixture 'missing' -MissingNotice
    Expect-Rejection { Stage $missing 'missing-out' } 'Expected exactly one archive entry'
    $duplicate = New-Fixture 'duplicate' -DuplicateDll
    Expect-Rejection { Stage $duplicate 'duplicate-out' } 'Expected exactly one archive entry'
    $abi = New-Fixture 'abi' -Abi 2
    Expect-Rejection { Stage $abi 'abi-out' } 'does not describe a supported'
    Expect-Rejection { Stage $good 'staged' } 'already exists'
    foreach ($failed in @('bad-outer','bad-inner-out','missing-out','duplicate-out','abi-out')) {
        if (Test-Path -LiteralPath (Join-Path $root $failed)) { throw "Failed staging created $failed." }
    }
    Write-Host 'Pathwork staging regression passed: valid, bad outer SHA, bad manifest SHA, missing notice, duplicate DLL, bad ABI, existing destination.'
} finally {
    # Only remove this test's fresh, explicitly generated temporary directory.
    $resolved = (Resolve-Path -LiteralPath $root).Path
    if ($resolved -eq $root -and [System.IO.Path]::GetFileName($resolved) -match '^palcalc-pathwork-stage-test-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
