# Optional Pathwork solver backend

PalCalc's existing managed solver remains the default. The experimental native
backend uses the same .NET request, status, cancellation/pause control, and
result types as the managed solver. A pinned native Windows x64 release can be
distributed alongside the application, but no native binary is committed to
this repository or required for a normal Classic-only build.

## Using the packaged solver or a compatible DLL

Extract the whole Pathwork-enabled ZIP together. In the solver settings panel:

- Choose **Classic (C#)** or **Pathwork (Rust)**. Classic remains the default
  for old installations and does not load any DLL.
- The default DLL is `Pathwork/palcalc_solver.dll` relative to the application,
  not the working directory. Selecting Pathwork validates it automatically.
  Optionally browse for a trusted absolute DLL path and validate it; clearing
  the field returns to the default. The version, ABI, and bundle/legacy bridge
  capability are shown. A different DLL requires a restart once a native
  search has actually loaded a library.
- Select Legacy-compatible or Improved inheritance accuracy. Advanced options
  expose corrected IVs and passives individually (Custom if mixed).
  Adaptive and player interaction costs are visibly disabled because PalCalc
  does not yet present the conditional plans. Unsupported options prevent a
  native run, rather than being silently ignored.

The choice and any explicit DLL override persist in machine-local application
settings. The automatic packaged path is not persisted, so moving the extracted
application or upgrading it does not preserve an obsolete installation path.
Each queued job captures its own backend and flags. Old result snapshots do
not claim a backend; new result snapshots record the selected backend and
accuracy without saving the DLL path. The optional fields are backward
readable without a storage version bump.

Modern DLLs expose an optional bundled-data entry point; the bridge checks
version and exact fingerprint of PalCalc's embedded DB/breeding resources,
maps native ordered internal identities, and rejects mismatched bundles.
It does not send the full breeding database on each solve. Old ABI 1 DLLs
without this capability retain the original data-upload path and only support
the accuracy modes advertised by the DLL. PALCALC_PATHWORK_DLL can suggest
a path to the UI when the packaged DLL is absent, but does not implicitly
select the backend. An explicit stored override takes precedence. Direct .NET
callers may still use:

    var solver = new BreedingSolver(BreedingSolverBackend.Pathwork, absoluteDllPath,
        PathworkAccuracyOptions.Improved);
    var result = solver.Solve(request, controller);

The parameterless constructor is managed; FromEnvironment() remains an
explicit opt-in helper for non-UI callers and native tests. There is no
automatic retry with a different backend after an error.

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

- The DLL uses ordinary fixed-plan results; the additive accuracy selection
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
