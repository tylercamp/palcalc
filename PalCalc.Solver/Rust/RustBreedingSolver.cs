#nullable enable
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using PalCalc.Solver.PalReference;
using PalCalc.Solver.Processing;
using PalCalc.Solver.ResultPruning;
using Serilog;

namespace PalCalc.Solver.Rust;

/// <summary>
/// Runs a search in the Rust solver. Used like the C# <see cref="BreedingSolver"/>: same
/// request, same <see cref="SolverStateController"/> for Pause/Cancel, same progress events.
/// A request Rust can't read (for example, unknown game data) throws a <see cref="RustSolverException"/>.
/// </summary>
public sealed class RustBreedingSolver(string libraryPath, PathworkAccuracyOptions? accuracyOptions = null)
{
    /// <summary>Raised on the thread that called <see cref="Solve"/>.</summary>
    public event Action<SolverStatus>? StatusUpdated;

    public TimeSpan StatusUpdateInterval { get; set; } = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// Runs the search and blocks until it ends. Throws <see cref="RustSolverException"/>
    /// when the library rejects the request, and rethrows anything a
    /// <see cref="StatusUpdated"/> handler threw (the search is canceled first).
    /// </summary>
    public unsafe RustSolverResult Solve(BreedingSolverRequest request, SolverStateController controller)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(controller);

        var timer = Stopwatch.StartNew();
        var logger = Log.ForContext<RustBreedingSolver>();
        var call = new CallState(this, controller, logger, timer);
        var accuracy = accuracyOptions ?? PathworkAccuracyOptions.Legacy;
        PathworkLibraryInfo? library = null;
        var stage = "Configure";

        RustRunContext Context(RustRunContext? initial = null) => new(
            library?.Version ?? initial?.SolverVersion, library?.AbiVersion ?? initial?.AbiVersion,
            library?.BundleVersion ?? initial?.DatabaseVersion ?? request.Settings.DB?.Version,
            library?.BundleFingerprint ?? initial?.DatabaseFingerprint, accuracy,
            call.LastPhase ?? initial?.LastPhase ?? stage, call.LastStep, timer.ElapsedMilliseconds, call.RunId, stage);

        try
        {
            // The ABI does not carry arbitrary C# pruning delegates. Never silently
            // substitute the native default for a caller's custom policy.
            if (!ReferenceEquals(request.Settings.ResultPruning, ResultPruningPolicy.Default))
                throw new RustSolverException("Pathwork does not support custom result-pruning policies. Use the managed solver.");

            library = RustSolverLibrary.Configure(libraryPath);
            logger.Information("Pathwork solve starting: {@RunContext}", Context());
            if (!accuracy.IsSupportedBy(library.AccuracyCapabilities))
                throw new RustSolverException("The selected Pathwork DLL does not support the requested corrected inheritance options.");

            stage = "LoadData";
            // Prefer Pathwork's immutable native-owned bundle; old ABI 1 binaries
            // retain their original upload path. A bundle mismatch is an explicit
            // failure, never silently replaced with a different dataset.
            using var data = library.HasBundledData
                ? RustGameData.LoadBundled(request.Settings.DB, request.Settings.BreedingDB)
                : RustGameData.Load(request.Settings.DB, request.Settings.BreedingDB, includeSourceVersion: !accuracy.IsLegacy);
            stage = "SerializeRequest";
            var requestJson = SolveRequestWriter.Write(request, data, StatusUpdateInterval,
                library.AccuracyCapabilities != PathworkAccuracyCapabilities.None ? accuracy : null);

            stage = "Solve";
            var handle = GCHandle.Alloc(call);
            RustReply reply;
            try
            {
                reply = RustSolverLibrary.Solve(requestJson, &OnStatus, &CheckControl, GCHandle.ToIntPtr(handle));
            }
            finally
            {
                handle.Free();
                // The handle inside `data` must outlive the call.
                GC.KeepAlive(data);
            }

            if (call.HandlerException is { } thrown)
            {
                logger.Error(thrown, "Pathwork managed progress callback failed: {@RunContext}", Context());
                // If a native error also arrived, keep its diagnostic in the log
                // without replacing the original managed exception/stack.
                if (reply.Diagnostic is { } diagnostic)
                    logger.Error("Additional Pathwork native failure: {@Diagnostic}", diagnostic);
                ExceptionDispatchInfo.Throw(thrown);
            }
            if (!reply.IsSuccess)
                throw reply.ToException();

            stage = "ReadResults";
            var result = RustResultReader.Read(reply.Json!, request, data);
            logger.Information("Pathwork solve finished, canceled={Canceled}: {@RunContext}", result.IsCanceled, Context());
            return result;
        }
        catch (RustSolverException e)
        {
            e.RunContext = Context(e.RunContext);
            if (e.IsInternalError)
                logger.Error(e, "Pathwork internal failure: {@Diagnostic}; {@RunContext}", e.Diagnostic, e.RunContext);
            else
                logger.Warning(e, "Pathwork solver rejected the operation: {@RunContext}", e.RunContext);
            throw;
        }
    }

    private sealed class CallState(RustBreedingSolver solver, SolverStateController controller, ILogger logger, Stopwatch timer)
    {
        public RustBreedingSolver Solver { get; } = solver;
        public SolverStateController Controller { get; } = controller;
        public Exception? HandlerException { get; set; }
        public string? LastPhase { get; set; }
        public int? LastStep { get; set; }
        public string RunId { get; } = Guid.NewGuid().ToString("N");

        public void RecordProgress(SolverStatus snapshot)
        {
            // Persist only transitions, never every progress tick or candidate.
            // This is also useful if the process dies before a reply is received.
            var phase = snapshot.CurrentPhase.ToString();
            if (LastPhase != phase || LastStep != snapshot.CurrentStepIndex)
            {
                LastPhase = phase;
                LastStep = snapshot.CurrentStepIndex;
                logger.Information("Pathwork progress {RunId}, phase={Phase}, step={Step}, elapsed={ElapsedMs}ms",
                    RunId, LastPhase, LastStep, timer.ElapsedMilliseconds);
            }
        }
    }

    // Both callbacks run inside Rust's call stack, so neither may throw.

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static unsafe void OnStatus(IntPtr user, NativeStatus* status)
    {
        var call = (CallState)GCHandle.FromIntPtr(user).Target!;
        try
        {
            var snapshot = status->ToSolverStatus();
            call.RecordProgress(snapshot);
            call.Solver.StatusUpdated?.Invoke(snapshot);
        }
        catch (Exception ex)
        {
            // Rethrown by Solve; CheckControl cancels the search meanwhile.
            call.HandlerException ??= ex;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int CheckControl(IntPtr user)
    {
        try
        {
            var call = (CallState)GCHandle.FromIntPtr(user).Target!;
            if (call.HandlerException is not null || call.Controller.CancellationToken.IsCancellationRequested)
                return ControlCancel;
            return call.Controller.IsPaused ? ControlPause : ControlRun;
        }
        catch
        {
            return ControlCancel;
        }
    }

    // Answers to Rust's control check (ControlCallback in lib.rs).
    private const int ControlRun = 0;
    private const int ControlPause = 1;
    private const int ControlCancel = 2;
}

/// <summary>What a Rust search found. A canceled search has no results, like the C# solver.</summary>
public sealed class RustSolverResult
{
    public required IReadOnlyList<IPalReference> Results { get; init; }
    public required bool IsCanceled { get; init; }

    /// <summary>Rust's reply as sent, so tests can compare its numbers with C#'s.</summary>
    internal string RawJson { get; init; } = "";
}

/// <summary>
/// Twin of <c>Status</c> in crates/palcalc-solver/src/solve.rs (<c>#[repr(C)]</c>):
/// same fields, same order, same sizes.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeStatus
{
    public int Phase;
    public int StepIndex;
    public int TargetSteps;
    public int IsPaused;
    public int IsCanceled;
    public int Reserved;
    public long WorkSize;
    public long WorkProcessed;
    public long TotalWorkProcessed;

    public readonly SolverStatus ToSolverStatus() => new()
    {
        CurrentPhase = (SolverPhase)Phase,
        CurrentStepIndex = StepIndex,
        TargetSteps = TargetSteps,
        IsPaused = IsPaused != 0,
        IsCanceled = IsCanceled != 0,
        CurrentWorkSize = WorkSize,
        WorkProcessedCount = WorkProcessed,
        TotalWorkProcessedCount = TotalWorkProcessed,
    };
}
