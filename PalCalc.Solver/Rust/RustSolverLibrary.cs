#nullable enable
using System.Runtime.InteropServices;
using System.Text.Json;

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
    private static string? libraryPath;

    static RustSolverLibrary()
    {
        NativeLibrary.SetDllImportResolver(typeof(RustSolverLibrary).Assembly,
            (name, assembly, searchPath) => name == LibraryName
                ? libraryHandle != IntPtr.Zero ? libraryHandle : throw new DllNotFoundException("No Pathwork DLL has been selected.")
                : IntPtr.Zero);
    }

    // The native imports are bound for the life of the process. Refuse to swap
    // DLLs under live handles or to probe unrelated DLLs on the search path.
    public static unsafe void Configure(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new RustSolverException("Pathwork requires the full path to a compatible native DLL.");
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
            throw new RustSolverException($"The Pathwork DLL was not found at '{fullPath}'. Use the managed backend or supply the correct DLL.");
        lock (LibraryLock)
        {
            if (libraryHandle != IntPtr.Zero)
            {
                if (!string.Equals(libraryPath, fullPath, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                    throw new RustSolverException("A different Pathwork DLL is already loaded. Restart PalCalc to select another library.");
                return;
            }

            IntPtr handle = IntPtr.Zero;
            try
            {
                handle = NativeLibrary.Load(fullPath);
                if (!NativeLibrary.TryGetExport(handle, "pcs_pathwork_abi_version", out var abi))
                    throw new RustSolverException("This is not a supported Pathwork solver DLL (missing ABI version export).");
                var abiVersion = ((delegate* unmanaged[Cdecl]<uint>)abi)();
                if (abiVersion != ExpectedAbi)
                    throw new RustSolverException($"Unsupported Pathwork ABI {abiVersion}; this PalCalc build expects ABI {ExpectedAbi}.");

                foreach (var export in new[] { "pcs_version", "pcs_load_game_data", "pcs_unload_game_data",
                    "pcs_solve", "pcs_free_string", "pcs_echo_json", "pcs_check_math", "pcs_start_candidates" })
                {
                    if (!NativeLibrary.TryGetExport(handle, export, out _))
                        throw new RustSolverException($"The Pathwork DLL is missing required entry point '{export}'.");
                }
                libraryPath = fullPath;
                libraryHandle = handle;
                handle = IntPtr.Zero;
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

        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            if (root.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True
                && root.TryGetProperty("value", out var value))
            {
                return RustReply.Success(value.GetRawText());
            }

            var error = root.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.String
                ? e.GetString()
                : null;
            return RustReply.Failure(error ?? "The Rust solver reported an error without a message.");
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
    public static RustReply Success(string json) => new(true, json, null);

    public static RustReply Failure(string error) => new(false, null, error);
}
