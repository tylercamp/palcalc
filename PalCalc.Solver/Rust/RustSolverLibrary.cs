#nullable enable
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Serilog;

namespace PalCalc.Solver.Rust;

/// <summary>
/// The Rust solver library (<c>libpalcalc_solver.so</c> / <c>palcalc_solver.dll</c>).
/// Every call that can fail returns a JSON envelope; this class turns it into a
/// <see cref="RustReply"/> so callers do not manage native reply pointers.
/// </summary>
public static partial class RustSolverLibrary
{
    private const uint ExpectedAbi = 1;
    private const string LibraryName = "palcalc_solver";
    private static readonly Lock LibraryLock = new();
    private static IntPtr libraryHandle;
    private static PathworkLibraryInfo? libraryInfo;

    static RustSolverLibrary()
    {
        NativeLibrary.SetDllImportResolver(typeof(RustSolverLibrary).Assembly,
            (name, assembly, searchPath) => name == LibraryName
                ? libraryHandle != IntPtr.Zero ? libraryHandle : throw new DllNotFoundException("No Pathwork DLL has been selected.")
                : IntPtr.Zero);
    }

    // A validation probe must not bind the process's native imports. Only
    // Configure pins the selected library; running/queued native jobs keep it.
    public static PathworkLibraryInfo Inspect(string path)
    {
        var fullPath = ValidatePath(path);
        lock (LibraryLock)
        {
            if (libraryInfo != null)
                return RequireSameLibrary(fullPath);

            try
            {
                var (handle, info) = LoadValidated(fullPath);
                NativeLibrary.Free(handle);
                return info;
            }
            catch (RustSolverException ex) when (ex.IsInternalError)
            {
                Log.ForContext(typeof(RustSolverLibrary)).Error(ex,
                    "Pathwork inspection failed: {@Diagnostic}; {@RunContext}", ex.Diagnostic, ex.RunContext);
                throw;
            }
        }
    }

    public static PathworkLibraryInfo Configure(string path)
    {
        var fullPath = ValidatePath(path);
        lock (LibraryLock)
        {
            if (libraryInfo != null)
                return RequireSameLibrary(fullPath);
            var (handle, info) = LoadValidated(fullPath);
            libraryHandle = handle;
            libraryInfo = info;
            return info;
        }
    }

    private static string ValidatePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new RustSolverException("Pathwork requires the full path to a compatible native DLL.");
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
        {
            throw new RustSolverException($"Invalid Pathwork DLL path: {ex.Message}");
        }
        if (!File.Exists(fullPath))
            throw new RustSolverException($"The Pathwork DLL was not found at '{fullPath}'. Use the managed backend or supply the correct DLL.");
        return fullPath;
    }

    private static PathworkLibraryInfo RequireSameLibrary(string fullPath)
    {
        if (!string.Equals(libraryInfo!.Path, fullPath, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new RustSolverException("A different Pathwork DLL is already loaded. Restart PalCalc to select another library.");
        return libraryInfo;
    }

    private static unsafe (IntPtr Handle, PathworkLibraryInfo Info) LoadValidated(string fullPath)
    {
        IntPtr handle = IntPtr.Zero;
        var timer = Stopwatch.StartNew();
        uint? loadedAbi = null;
        string? loadedVersion = null;
        try
        {
            handle = NativeLibrary.Load(fullPath);
            if (!NativeLibrary.TryGetExport(handle, "pcs_pathwork_abi_version", out var abi))
                throw new RustSolverException("This is not a supported Pathwork solver DLL (missing ABI version export).");
            var abiVersion = ((delegate* unmanaged[Cdecl]<uint>)abi)();
            loadedAbi = abiVersion;
            if (abiVersion != ExpectedAbi)
                throw new RustSolverException($"Unsupported Pathwork ABI {abiVersion}; this PalCalc build expects ABI {ExpectedAbi}.");

            foreach (var export in new[] { "pcs_version", "pcs_load_game_data", "pcs_unload_game_data",
                "pcs_solve", "pcs_free_string", "pcs_echo_json", "pcs_check_math", "pcs_start_candidates" })
            {
                if (!NativeLibrary.TryGetExport(handle, export, out _))
                    throw new RustSolverException($"The Pathwork DLL is missing required entry point '{export}'.");
            }
            var versionExport = NativeLibrary.GetExport(handle, "pcs_version");
            var version = Marshal.PtrToStringUTF8(((delegate* unmanaged[Cdecl]<IntPtr>)versionExport)()) ?? "";
            loadedVersion = version;
            var capabilities = NativeLibrary.TryGetExport(handle, "pcs_pathwork_accuracy_capabilities", out var cap)
                ? (PathworkAccuracyCapabilities)((delegate* unmanaged[Cdecl]<uint>)cap)()
                : PathworkAccuracyCapabilities.None;
            var hasBundle = NativeLibrary.TryGetExport(handle, "pcs_load_bundled_game_data", out var bundle);
            var (bundleVersion, fingerprint) = hasBundle ? InspectBundle(handle, bundle) : (null, null);
            var result = (handle, new PathworkLibraryInfo(fullPath, abiVersion, version, capabilities, hasBundle, bundleVersion, fingerprint));
            handle = IntPtr.Zero;
            return result;
        }
        catch (RustSolverException ex) when (ex.IsInternalError)
        {
            ex.RunContext = new(loadedVersion, loadedAbi, null, null, null, "InspectBundle", null, timer.ElapsedMilliseconds);
            throw;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            throw new RustSolverException($"The Pathwork DLL couldn't be loaded: {ex.Message}");
        }
        finally
        {
            if (handle != IntPtr.Zero)
                NativeLibrary.Free(handle);
        }
    }

    private static unsafe (string Version, string Fingerprint) InspectBundle(IntPtr library, IntPtr export)
    {
        var load = (delegate* unmanaged[Cdecl]<IntPtr>)export;
        var free = (delegate* unmanaged[Cdecl]<IntPtr, void>)NativeLibrary.GetExport(library, "pcs_free_string");
        var unload = (delegate* unmanaged[Cdecl]<ulong, int>)NativeLibrary.GetExport(library, "pcs_unload_game_data");
        var reply = load();
        if (reply == IntPtr.Zero) throw new RustSolverException("Pathwork did not return its bundled data identity.");
        ulong dataHandle = 0;
        try
        {
            var parsed = ParseReply(Marshal.PtrToStringUTF8(reply) ?? "");
            if (!parsed.IsSuccess) throw parsed.ToException();
            using var doc = JsonDocument.Parse(parsed.Json!);
            var value = doc.RootElement;
            dataHandle = value.GetProperty("handle").GetUInt64();
            if (dataHandle == 0) throw new RustSolverException("Pathwork did not return a valid data handle.");
            return (value.GetProperty("version").GetString() ?? "", value.GetProperty("fingerprint").GetString() ?? "");
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new RustSolverException($"Pathwork returned an invalid data identity: {ex.Message}");
        }
        finally
        {
            free(reply);
            if (dataHandle != 0) unload(dataHandle);
        }
    }

    /// <summary>The library's version, for example <c>0.1.0</c>.</summary>
    public static string Version() =>
        Marshal.PtrToStringUTF8(Native.pcs_version()) ?? "";

    /// <summary>
    /// Sends <paramref name="json"/> to Rust and gets it back. Proves the bridge
    /// carries data both ways, the same way <see cref="RustBreedingSolver"/> sends searches.
    /// </summary>
    public static RustReply EchoJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return TakeReply(Native.pcs_echo_json(json));
    }

    /// <summary>Loads the native-owned immutable database and its identity map.</summary>
    public static unsafe RustReply LoadBundledGameData()
    {
        if (libraryHandle == IntPtr.Zero || !NativeLibrary.TryGetExport(libraryHandle, "pcs_load_bundled_game_data", out var export))
            throw new RustSolverException("The selected Pathwork DLL does not provide a bundled game data snapshot.");
        return TakeReply(((delegate* unmanaged[Cdecl]<IntPtr>)export)());
    }

    /// <summary>
    /// Sends game data JSON (UTF-8) to Rust. On success the reply's JSON is <c>{"handle":N}</c>.
    /// Most callers want <see cref="RustGameData.Load"/> instead.
    /// </summary>
    public static unsafe RustReply LoadGameData(ReadOnlySpan<byte> utf8Json)
    {
        var text = WithNul(utf8Json);
        fixed (byte* ptr = text)
            return TakeReply(Native.pcs_load_game_data(ptr));
    }

    /// <summary>
    /// Test-only: evaluates a batch of formulas in Rust (see math_check.rs) so tests can
    /// compare each against the C# solver. On success the reply's JSON is an array of
    /// results: float bits, ticks, or integers, and null where C# would reject the input.
    /// </summary>
    public static unsafe RustReply CheckMath(ReadOnlySpan<byte> utf8Json)
    {
        var text = WithNul(utf8Json);
        fixed (byte* ptr = text)
            return TakeReply(Native.pcs_check_math(ptr));
    }

    /// <summary>
    /// Test-only: the Pals Rust would start a search from (C# InitialPalBuilder), with the
    /// values Rust worked out for each. On success the reply's JSON is <c>{"candidates":[...]}</c>.
    /// </summary>
    public static RustReply StartCandidates(BreedingSolverRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var data = RustGameData.Load(request.Settings.DB, request.Settings.BreedingDB);
        var text = WithNul(SolveRequestWriter.Write(request, data, TimeSpan.Zero));
        unsafe
        {
            fixed (byte* ptr = text)
            {
                var reply = TakeReply(Native.pcs_start_candidates(ptr));
                GC.KeepAlive(data);
                return reply;
            }
        }
    }

    /// <summary>Releases game data. Returns false if the handle wasn't loaded.</summary>
    public static bool UnloadGameData(ulong handle) => Native.pcs_unload_game_data(handle) != 0;

    /// <summary>
    /// Runs one search and blocks until it ends. <paramref name="onStatus"/> and
    /// <paramref name="checkControl"/> are called back on this thread with <paramref name="user"/>.
    /// They must never throw: an exception can't cross back into Rust.
    /// </summary>
    internal static unsafe RustReply Solve(
        ReadOnlySpan<byte> utf8Request,
        delegate* unmanaged[Cdecl]<IntPtr, NativeStatus*, void> onStatus,
        delegate* unmanaged[Cdecl]<IntPtr, int> checkControl,
        IntPtr user)
    {
        var text = WithNul(utf8Request);
        fixed (byte* ptr = text)
            return TakeReply(Native.pcs_solve(ptr, onStatus, checkControl, user));
    }

    private static byte[] WithNul(ReadOnlySpan<byte> utf8)
    {
        // Rust reads up to the first NUL; JSON from Utf8JsonWriter never contains one.
        var text = new byte[utf8.Length + 1];
        utf8.CopyTo(text);
        return text;
    }

    /// <summary>Copies a reply string out of Rust, frees it, and reads the envelope.</summary>
    private static RustReply TakeReply(IntPtr reply)
    {
        if (reply == IntPtr.Zero)
            return RustReply.Failure("The Rust solver sent no reply.");

        string text;
        try
        {
            text = Marshal.PtrToStringUTF8(reply) ?? "";
        }
        finally
        {
            Native.pcs_free_string(reply);
        }

        return ParseReply(text);
    }

    // Kept separate from ownership of native strings so malformed and older
    // envelopes can be tested without a native library.
    internal static RustReply ParseReply(string text)
    {
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return RustReply.Failure("The Rust solver's reply was not a JSON object.");
            if (root.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True
                && root.TryGetProperty("value", out var value))
            {
                return RustReply.Success(value.GetRawText());
            }

            var error = root.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.String
                ? e.GetString()
                : null;
            return RustReply.Failure(
                error ?? "The Rust solver reported an error without a message.", RustDiagnostic.FromReply(root));
        }
        catch (JsonException ex)
        {
            return RustReply.Failure($"The Rust solver's reply couldn't be read: {ex.Message}");
        }
    }

    /// <summary>
    /// Raw imports. Names match the <c>pcs_*</c> functions in crates/palcalc-solver/src/lib.rs.
    /// The resolver binds only to the explicitly configured, ABI-validated DLL.
    /// </summary>
    private static partial class Native
    {
        private const string Library = LibraryName;

        // Static string owned by Rust: never freed.
        [LibraryImport(Library)]
        internal static partial IntPtr pcs_version();

        // Returns a string the caller must free with pcs_free_string.
        [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
        internal static partial IntPtr pcs_echo_json(string input);

        [LibraryImport(Library)]
        internal static partial void pcs_free_string(IntPtr text);

        // Returns a string the caller must free with pcs_free_string.
        [LibraryImport(Library)]
        internal static unsafe partial IntPtr pcs_load_game_data(byte* input);

        [LibraryImport(Library)]
        internal static partial int pcs_unload_game_data(ulong handle);

        // Test-only. Returns a string the caller must free.
        [LibraryImport(Library)]
        internal static unsafe partial IntPtr pcs_check_math(byte* input);

        // Test-only. Returns a string the caller must free.
        [LibraryImport(Library)]
        internal static unsafe partial IntPtr pcs_start_candidates(byte* input);

        // Blocks until the search ends. Returns a string the caller must free.
        [LibraryImport(Library)]
        internal static unsafe partial IntPtr pcs_solve(
            byte* request,
            delegate* unmanaged[Cdecl]<IntPtr, NativeStatus*, void> onStatus,
            delegate* unmanaged[Cdecl]<IntPtr, int> checkControl,
            IntPtr user);
    }
}

/// <summary>
/// One answer from the Rust library: either <see cref="Json"/> (the "value" part of
/// the reply) or a readable <see cref="Error"/>.
/// </summary>
public sealed record RustReply(bool IsSuccess, string? Json, string? Error)
{
    public RustDiagnostic? Diagnostic { get; init; }
    public static RustReply Success(string json) => new(true, json, null);
    public static RustReply Failure(string error, RustDiagnostic? diagnostic = null) =>
        new(false, null, error) { Diagnostic = diagnostic };
    internal RustSolverException ToException() => new(Error ?? "The Rust solver reported an error without a message.", Diagnostic);
}
