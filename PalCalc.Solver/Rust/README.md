# Optional Pathwork solver backend

PalCalc's existing managed solver remains the default. The experimental native
backend uses the same .NET request, status, cancellation/pause control, and
result types as the managed solver. No native code or binary is included,
fetched, built, or required by PalCalc's build.

## Using a compatible DLL

Supply a trusted, separately built Windows x64 Pathwork solver DLL exposing
the C ABI documented in PROTOCOL.md (ABI 1). In the solver settings panel:

- Choose **Classic (C#)** or **Pathwork (Rust)**. Classic remains the default
  for old installations and does not load any DLL.
- Browse for a trusted absolute DLL path and validate it. The version, ABI,
  and bundle/legacy bridge capability are shown. A different DLL requires a
  restart once a native search has actually loaded a library.
- Select Legacy-compatible or Improved inheritance accuracy. Advanced options
  expose corrected IVs and passives individually (Custom if mixed).
  Adaptive and player interaction costs are visibly disabled because PalCalc
  does not yet present the conditional plans. Unsupported options prevent a
  native run, rather than being silently ignored.

The choice and the DLL path persist in machine-local application settings.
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
a path to the UI, but no longer implicitly selects the backend. Direct .NET
callers may still use:

    var solver = new BreedingSolver(BreedingSolverBackend.Pathwork, absoluteDllPath,
        PathworkAccuracyOptions.Improved);
    var result = solver.Solve(request, controller);

The parameterless constructor is managed; FromEnvironment() remains an
explicit opt-in helper for non-UI callers and native tests. There is no
automatic retry with a different backend after an error.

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
