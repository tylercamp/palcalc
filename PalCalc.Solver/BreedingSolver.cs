using PalCalc.Solver.Processing;
using PalCalc.Solver.Rust;

namespace PalCalc.Solver;

public enum BreedingSolverBackend
{
    Managed,
    Pathwork,
}

/// <summary>
/// Runs a full breeding-path search and reports progress through status
/// snapshots. The request supplies all run-specific data and constraints.
/// </summary>
public sealed class BreedingSolver
{
    public const string PathworkLibraryEnvironmentVariable = "PALCALC_PATHWORK_DLL";

    private readonly string pathworkLibraryPath;
    public PathworkAccuracyOptions AccuracyOptions { get; }
    public BreedingSolverBackend Backend { get; }

    public BreedingSolver() : this(BreedingSolverBackend.Managed) { }

    public BreedingSolver(BreedingSolverBackend backend, string pathworkLibraryPath = null, PathworkAccuracyOptions accuracyOptions = null)
    {
        if (!Enum.IsDefined(backend))
            throw new ArgumentOutOfRangeException(nameof(backend));
        if (backend == BreedingSolverBackend.Pathwork && string.IsNullOrWhiteSpace(pathworkLibraryPath))
            throw new ArgumentException("Pathwork requires an explicit path to a compatible native DLL.", nameof(pathworkLibraryPath));
        if (backend == BreedingSolverBackend.Managed && pathworkLibraryPath != null)
            throw new ArgumentException("A native DLL path is only valid for the Pathwork backend.", nameof(pathworkLibraryPath));

        AccuracyOptions = accuracyOptions ?? PathworkAccuracyOptions.Legacy;
        if (backend == BreedingSolverBackend.Managed && !AccuracyOptions.IsLegacy)
            throw new ArgumentException("Corrected inheritance options require Pathwork.", nameof(accuracyOptions));
        Backend = backend;
        this.pathworkLibraryPath = pathworkLibraryPath;
    }

    /// <summary>Explicit application opt-in by supplying PALCALC_PATHWORK_DLL. Otherwise managed.</summary>
    public static BreedingSolver FromEnvironment()
    {
        var path = Environment.GetEnvironmentVariable(PathworkLibraryEnvironmentVariable);
        return string.IsNullOrWhiteSpace(path)
            ? new BreedingSolver()
            : new BreedingSolver(BreedingSolverBackend.Pathwork, path);
    }

    public event Action<SolverStatus> StatusUpdated;

    public TimeSpan StatusUpdateInterval { get; set; } = TimeSpan.FromMilliseconds(100);

    public BreedingSolverResult Solve(
        BreedingSolverRequest request,
        SolverStateController controller
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(controller);

        if (Backend == BreedingSolverBackend.Pathwork)
        {
            var native = new RustBreedingSolver(pathworkLibraryPath, AccuracyOptions)
            {
                StatusUpdateInterval = StatusUpdateInterval
            };
            native.StatusUpdated += status => StatusUpdated?.Invoke(status);
            var result = native.Solve(request, controller);
            return new(result.Results, result.IsCanceled || controller.CancellationToken.IsCancellationRequested);
        }

        var context = SolverRunContext.Create(request, controller);
        var run = new SolverRun(
            context,
            status => StatusUpdated?.Invoke(status),
            StatusUpdateInterval
        );
        return new(
            run.Execute(),
            controller.CancellationToken.IsCancellationRequested
        );
    }
}
