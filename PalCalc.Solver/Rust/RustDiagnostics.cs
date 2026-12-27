#nullable enable
using System.Text.Json;

namespace PalCalc.Solver.Rust;

/// <summary>Bounded diagnostic from an internal Rust error. Older ABI 1 libraries omit it.</summary>
public sealed record RustDiagnostic(string Kind, string Message, string Operation,
    string? Location = null, string? Backtrace = null, string? Thread = null)
{
    internal static RustDiagnostic? FromReply(JsonElement root)
    {
        if (!root.TryGetProperty("diagnostic", out var diagnostic) || diagnostic.ValueKind != JsonValueKind.Object)
            return null;

        string? Read(string name, int maxLength)
        {
            if (!diagnostic.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
                return null;
            var text = value.GetString()!;
            return Limit(text, maxLength);
        }

        // Unknown future kinds are ordinary solver errors to this ABI 1 consumer.
        if (Read("kind", 32) != "panic") return null;
        return new("panic", Read("message", 4096) ?? "Unknown panic",
            Read("operation", 128) ?? "unknown", Read("location", 1024),
            Read("backtrace", 32768), Read("thread", 256));
    }

    internal static string Limit(string text, int maxLength) =>
        text.Length > maxLength ? text[..maxLength] + " [truncated]" : text;
}

/// <summary>Non-identifying context for support; no search request, save, or owned Pal details.</summary>
public sealed record RustRunContext(string? SolverVersion, uint? AbiVersion, string? DatabaseVersion,
    string? DatabaseFingerprint, PathworkAccuracyOptions? Accuracy, string? LastPhase,
    int? LastStep, long ElapsedMs, string? RunId = null, string? Stage = null);

/// <summary>A failure reported by, or about, the Rust solver, with a readable message.</summary>
public sealed class RustSolverException : Exception
{
    public RustSolverException(string message) : this(message, null) { }
    public RustSolverException(string message, RustDiagnostic? diagnostic) : base(message) =>
        Diagnostic = diagnostic;
    public RustDiagnostic? Diagnostic { get; }
    public bool IsInternalError => Diagnostic is not null;
    public RustRunContext? RunContext { get; internal set; }
}
