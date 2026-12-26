# Optional Pathwork solver backend

PalCalc's existing managed solver remains the default. The experimental native
backend uses the same .NET request, status, cancellation/pause control, and
result types as the managed solver. No native code or binary is included,
fetched, built, or required by PalCalc's build.

## Using a compatible DLL

Supply a trusted, separately built Windows x64 Pathwork solver DLL exposing
the C ABI documented in PROTOCOL.md (ABI 1). Set the full absolute path in the
process environment before launching PalCalc, for example in PowerShell:

    $env:PALCALC_PATHWORK_DLL = 'C:\path\to\palcalc_solver.dll'
    & 'C:\path\to\PalCalc.exe'

To restore the managed backend, launch without this environment variable.
This enables native solving for actual breeding jobs; the XAML designer's
sample result, other unrelated tools, and direct parameterless .NET solver
constructors remain managed. There is no automatic retry with the other
backend when a native search fails: an explicit failure is preferable to
silently returning results from a different solver. A missing or incompatible
DLL fails with a readable error. Restart PalCalc to select another DLL.

.NET callers can choose explicitly:

    var solver = new BreedingSolver(BreedingSolverBackend.Pathwork, absoluteDllPath);
    var result = solver.Solve(request, controller);

Use the existing constructor for managed, or BreedingSolver.FromEnvironment()
to honor the application's opt-in variable.

## Scope

- The DLL uses the ordinary fixed-plan protocol, not all experimental native
  mechanics or adaptive-policy features.
- Supplies the current PalDB's raw inheritance weights and breeding database
  on each invocation; a mutable custom database cannot leave a stale cached
  native handle. Native data construction overhead is included in a full
  .NET call. Rejects contradictory raw versus derived mechanics tables and
  unsupported custom managed pruning delegates.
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
