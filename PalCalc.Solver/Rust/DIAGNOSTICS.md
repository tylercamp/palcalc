# Native solver diagnostics

The existing PalCalc crash reporting and log destination are retained. There is
no new solver option, runtime AI, separate process, or automatic upload.

## Failure modes

- A DLL load/version/database mismatch or ordinary bad request remains a
  managed `RustSolverException` with a readable message and no panic diagnostic.
  The job stops and the existing error dialog offers Classic as a fallback.
  There is no silent retry with different mechanics.
- A caught Rust panic returns the same ABI-1 `ok:false,error:string` envelope,
  optionally with `diagnostic` containing kind, message, operation, and available
  native location/backtrace/thread. Older libraries need not send this object.
  The C# exception preserves that data without replacing its readable message.
  Fields are bounded before log/export. PalCalc stops the job, logs the diagnostic
  at Error, and offers the existing support export as a local ZIP. It does not
  crash the app simply to get a crash log. The explicit export includes
  `native-diagnostic.json` alongside the usual logs/settings/save data, independent
  of logger buffering. Review that archive before sharing: it may contain recent
  game saves, as with current PalCalc support exports.
- Managed exceptions thrown by a progress handler are caught before they can
  cross the native boundary. The solver is canceled and the original managed
  exception/stack is rethrown after return. Unexpected managed exceptions still
  use the existing application-level release crash handler.
- A native access violation, process abort, out-of-memory termination or other
  hard failure may stop the entire app immediately. In-process managed exception
  handling does not guarantee CRASHLOG.zip for these cases. No global WER registry
  settings or live dump collection are enabled by default. A developer can
  request a matching dump from the user's explicit diagnostic session, using
  [Windows Error Reporting local dumps](https://learn.microsoft.com/windows/win32/wer/collecting-user-mode-dumps)
  or the debugger. Dumps can contain private process memory and must be reviewed
  and shared intentionally.

Serilog records a start/end or error boundary per solve and coarse phase/step
transitions (not every callback or candidate), including native
solver version, ABI, bundled database version/fingerprint where available,
accuracy flags, last reported phase/step, correlation ID and elapsed milliseconds. The records
do not include serialized requests, full owned-Pal data, or user/save names.
Native inspection panics are logged too. If inspection fails before discovering
the database identity, the unavailable fields remain blank; the settings page
points to the ordinary support export.

## Debugging

Use the same Rust source and Windows MSVC DLL/PDB pair that was actually
built, or reproduce with that source commit. The optimized release binary can
have a matching symbol sidecar; do not try to symbolicate it with a PDB from a
different build. For local development, a debug Rust build is more useful for
line stepping and local variables. In Visual Studio, enable native code
debugging in the C# launch profile and load matching DLL symbols (Modules).
This uses native/mixed-mode debugger support, not first-class Rust language
support. Rust values and optimized local variables may be displayed awkwardly,
and mixed stack traces may be incomplete. Standalone Cargo tests or a
synthetic JSON request offer a second independent reproduction route.

## Tests

The ordinary ABI parser and crash archive tests need no native library.
Set `PALCALC_PATHWORK_DLL` to a trusted ABI-1 DLL for the normal native tests.
For the actual caught-worker-panic integration test only, explicitly compile
the separate test DLL using the native project's `diagnostic-test-injection`
feature and set `PALCALC_PATHWORK_TEST_INJECTION=1`. This feature is not used
for release binaries; never enable this test hook in distribution. The synthetic
test exercises `BreedingSolver.Solve`, checks diagnostic propagation, Serilog
context/privacy, and a healthy subsequent solve.

    dotnet test PalCalc.Solver.Tests/PalCalc.Solver.Tests.csproj -c Release /p:Platform=x64 --filter 'FullyQualifiedName~RustDiagnosticTests|FullyQualifiedName~PathworkBackendTests'
    dotnet test PalCalc.UI.Tests/PalCalc.UI.Tests.csproj -c Release /p:Platform=x64 --filter FullyQualifiedName~NativeCrashSupportTests
