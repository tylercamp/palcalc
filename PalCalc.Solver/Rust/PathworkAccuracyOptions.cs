#nullable enable
namespace PalCalc.Solver.Rust;

[Flags]
public enum PathworkAccuracyCapabilities : uint
{
    None = 0,
    CorrectedIVs = 1,
    CorrectedPassives = 2,
}

public sealed record PathworkAccuracyOptions(bool CorrectedIVs = false, bool CorrectedPassives = false)
{
    public static PathworkAccuracyOptions Legacy { get; } = new();
    public static PathworkAccuracyOptions Improved { get; } = new(true, true);
    public bool IsLegacy => !CorrectedIVs && !CorrectedPassives;
    public bool IsSupportedBy(PathworkAccuracyCapabilities capabilities) =>
        (!CorrectedIVs || capabilities.HasFlag(PathworkAccuracyCapabilities.CorrectedIVs))
        && (!CorrectedPassives || capabilities.HasFlag(PathworkAccuracyCapabilities.CorrectedPassives));
}

public sealed record PathworkLibraryInfo(string Path, uint AbiVersion, string Version, PathworkAccuracyCapabilities AccuracyCapabilities, bool HasBundledData = false, string? BundleVersion = null, string? BundleFingerprint = null);
