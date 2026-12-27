# Pathwork solver backend

PalCalc's first native integration is intended to preserve the existing solver
controls, ordinary fixed-plan results and save workflows. A pinned native
Windows x64 release can be distributed beside the application, but a
Classic-only build does not require the native library.

## Using the solver

Extract the whole Pathwork-enabled ZIP together. A compatible packaged solver is
selected automatically, with no new accuracy presets or experimental controls.
The **Use Classic solver (troubleshooting)** checkbox explicitly forces the
original managed solver. If no native package is installed, Classic is available
as normal without checking this box. The status text identifies the active
solver or why validation failed.

The default native library is 'Pathwork/palcalc_solver.dll' relative to the
application, never the working directory. A package with a manifest but missing
DLL, incorrect ABI or mismatched bundled game-data fingerprint is an explicit
validation failure, not grounds to silently run another algorithm. Choose
Classic for troubleshooting or install the matching complete package. A failed
native search is never automatically rerun with Classic.

The automatic selection, Classic troubleshooting override and any historical
explicit DLL/accuracy preferences are stored as optional machine-local settings.
Old settings without a backend preference now use the automatic choice; historic
explicit Classic/Pathwork choices are retained. A packaged path is not stored
as an absolute path, so relocating the entire extracted application is safe.
Each queued job captures its own backend and flags; changing the troubleshooting
checkbox does not alter an in-flight job. Old result snapshots have no claimed
backend, and new snapshots record the actual backend and accuracy without the
local library path.

The C# user-interface release policy provisionally defaults to legacy-compatible
accuracy pending broader paired real-save validation of the corrected IV and
passive models. Verified corrections remain available through the library and
historic explicit development flags; these are not exposed as user-facing tuning
knobs. Before enabling either correction by default, compare the resulting
valid result sets, objective values and performance on representative saves, and
attribute any differences to independently verified mechanic corrections.
Adaptive policies, interaction costs and other experimental mechanics are out of
scope for this first release.

Modern DLLs use immutable native-owned bundled data. The bridge verifies their
version and exact raw-resource fingerprint against PalCalc, maps native ordered
internal identities, and does not upload the full breeding database on each
solve. A normal packaged DLL must provide that bundle. Older ABI 1 libraries
remain available on an explicit development path via the original upload
bridge. To test a trusted developer DLL without a packaged sidecar, set
PALCALC_PATHWORK_DLL; stored explicit development paths remain readable and take
precedence. Direct .NET callers may still opt into any supported accuracy flags:

    var solver = new BreedingSolver(BreedingSolverBackend.Pathwork, absoluteDllPath,
        PathworkAccuracyOptions.Improved);
    var result = solver.Solve(request, controller);

The parameterless library constructor is managed; FromEnvironment() is an
explicit opt-in helper for non-UI callers and native tests.

## Building and publishing a pinned release

A distributable Pathwork Windows x64 archive must contain ABI 1,
`release-manifest.json`, `palcalc_solver.dll`, and the upstream license
notices. Obtain the exact archive SHA-256 from the trusted release record,
not from the downloaded archive itself. In PowerShell, from the PalCalc root:

    $artifact = ./scripts/Stage-PathworkArtifact.ps1 -ArtifactZip 'C:\releases\pathwork-palworld-win-x64.zip' -ExpectedSha256 '<pinned archive SHA-256>' -Destination 'C:\temp\pathwork-staged'
    $pathworkArgs = @(
        "/p:PathworkArtifactDirectory=$($artifact.Directory)",
        "/p:PathworkArtifactDllSha256=$($artifact.DllSha256)"
    )
    dotnet publish PalCalc.UI/PalCalc.UI.csproj --configuration Release -r win-x64 /p:Platform=x64 /p:PublishProfile=Properties/PublishProfiles/Bundled.pubxml --output publish/Bundled @pathworkArgs
    dotnet publish PalCalc.UI/PalCalc.UI.csproj --configuration Release_NoBundle -r win-x64 /p:Platform=x64 /p:PublishProfile=Properties/PublishProfiles/NonBundled.pubxml --output publish/NonBundled @pathworkArgs

Use fresh staging and publish directories. The staging script verifies the
archive hash, supported platform/ABI, and manifest SHA-256 and byte sizes for
all redistributable files before extracting only those files. MSBuild verifies
the staged native DLL hash again, requires the manifest and all notices, and
keeps the native sidecar outside the .NET single-file bundle. Both publish
profiles place the identical DLL, manifest, and notices in a `Pathwork/`
subdirectory. The application still checks the ABI, capabilities, and exact
game DB fingerprint before a native solve; changing game data therefore
requires a matching native release.

For CI, fill `.github/pathwork-release.json` with the final public HTTPS
release-asset URL and independently recorded archive SHA-256. The pin is null
until distribution is approved; then the existing manual/release workflow
downloads and verifies that pin, and does not require access to a private
source repository. Do not put credentials or temporary authenticated URLs in
the pin. With a configured release pin the workflow produces:

- `PalCalc-NoBundle.zip`: ordinary app files plus `Pathwork/`.
- `PalCalc-Pathwork.zip`: single-file app EXE plus `Pathwork/` sidecar.
- `PalCalc.UI.exe`: existing Classic-only standalone artifact (copy the
  Pathwork sidecar beside it to use the native engine).

With no release pin, the old Classic-only distribution remains available.
Extract all files from a Pathwork-enabled ZIP. The standalone EXE by itself
does not contain the native engine and cannot automatically load it.

The release workflow checks the pinned archive staging regressions and runs
the native integration and WPF settings tests before publication. To reproduce
those gates locally after staging:

    ./scripts/Test-Stage-PathworkArtifact.ps1
    $env:PALCALC_PATHWORK_DLL = Join-Path $artifact.Directory 'palcalc_solver.dll'
    $env:PALCALC_PATHWORK_RELEASE_MANIFEST = Join-Path $artifact.Directory 'release-manifest.json'
    dotnet test PalCalc.Solver.Tests/PalCalc.Solver.Tests.csproj -c Release /p:Platform=x64 --filter FullyQualifiedName~PathworkBackendTests
    $env:PALCALC_PATHWORK_EXPECT_PACKAGE = '1'
    dotnet test PalCalc.UI.Tests/PalCalc.UI.Tests.csproj -c Release /p:Platform=x64 @pathworkArgs --filter FullyQualifiedName~BackendSettingsTests

A release package test checks the manifest against the native DLL's ABI,
library version, accuracy capabilities, and bundled data identity. The WPF
test uses the real app-relative copied DLL with no settings override.

## Scope

- The DLL uses ordinary fixed-plan results; the internal accuracy flags
  enables the verified v29 threshold IV and projected passive inheritance
  models, not adaptive policies or remaining experimental mechanics.
- New DLLs reuse native-owned immutable tables and ordered identities returned
  per handle. Custom game databases are not a supported normal-use path.
  Older DLLs may use the legacy upload path. Both reject unsupported custom
  managed pruning policies and contradictory raw/derived mechanics.
- Native results rebuild existing IPalReference trees; managed UI still uses
  its existing result presentation and simplification. Exact result ordering
  or universal speed/parity is not assumed.
- Tests run normally without native DLL; to exercise native-specific test
  cases, supply the DLL path via PALCALC_PATHWORK_DLL and run:

    dotnet test PalCalc.Solver.Tests/PalCalc.Solver.Tests.csproj -c Release -p:Platform=x64 --filter FullyQualifiedName~PathworkBackendTests

## Attribution

The C# bridge and protocol were adapted from the public Rusty PalCalc project
by zechs83 (github.com/zechs83/palcalc, commit
cc45521a70ddb4799b78b3d6ce233cb9b1ffde3d, rust/bridge). That workspace's
license explicitly places the bridge under MIT; its distinct GPL components
are not copied here. The original MIT notice is preserved in UPSTREAM-LICENSE.txt.
