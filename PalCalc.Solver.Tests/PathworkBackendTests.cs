using System.Security.Cryptography;
using System.Text.Json;
using PalCalc.Model;
using PalCalc.Solver.PalReference;
using PalCalc.Solver.Processing;
using PalCalc.Solver.ResultPruning;
using PalCalc.Solver.Rust;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace PalCalc.Solver.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PathworkBackendTests
{
    private static PalDB DB => SolverTestScenario.DB;

    private static BreedingSolver NativeSolver()
    {
        var path = Environment.GetEnvironmentVariable(BreedingSolver.PathworkLibraryEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(path))
            Assert.Inconclusive("Set PALCALC_PATHWORK_DLL to an ABI-compatible Pathwork DLL to exercise native integration.");
        return new BreedingSolver(BreedingSolverBackend.Pathwork, path);
    }

    private static BreedingSolverRequest Request(string pal, IEnumerable<PalInstance> owned,
        List<PassiveSkill>? requiredPassives = null, List<ActiveSkill>? requiredAttacks = null,
        string? wildParent = null, bool surgery = false, ResultPruningPolicy? pruning = null, int ivHp = 0)
    {
        var target = new PalSpecifier
        {
            Pal = pal.ToPal(DB),
            RequiredPassives = requiredPassives ?? [],
            RequiredAttacks = requiredAttacks ?? [],
            IV_HP = ivHp,
        };
        return new BreedingSolverRequest(target, new BreedingSolverSettings(
            db: DB,
            breedingDB: PalBreedingDB.LoadEmbedded(DB),
            gameSettings: new GameSettings(),
            ownedPals: owned,
            resultPruning: pruning ?? ResultPruningPolicy.Default,
            maxBreedingSteps: 1,
            maxSolverIterations: 1,
            maxWildPals: wildParent is not null ? 1 : 0,
            allowedWildPals: wildParent is not null ? [wildParent.ToPal(DB)] : [],
            bannedBredPals: [],
            maxInputIrrelevantPassives: 4,
            maxBredIrrelevantPassives: 0,
            maxEffort: TimeSpan.FromDays(7),
            maxThreads: 1,
            maxSurgeryCost: surgery ? 100_000 : 0,
            allowedSurgeryPassives: surgery ? target.RequiredPassives : [],
            skipSurgeryPassivesDuringSearch: false,
            useGenderReversers: false,
            specialCakePolicy: SpecialCakePolicy.Never,
            trainPals: false));
    }

    [TestMethod]
    public void ManagedDefaultDoesNotRequireNativeLibrary()
    {
        var request = Request("Anubis", [SolverTestScenario.Owned("Anubis", PalGender.FEMALE)]);
        var managed = new BreedingSolver();
        Assert.AreEqual(BreedingSolverBackend.Managed, managed.Backend);
        Assert.IsNotNull(managed.Solve(request, new SolverStateController()).Results.Single());

        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "palcalc_solver.dll");
        var native = new BreedingSolver(BreedingSolverBackend.Pathwork, missing);
        var error = Assert.ThrowsException<RustSolverException>(() => native.Solve(request, new SolverStateController()));
        StringAssert.Contains(error.Message, "not found");
        Assert.AreEqual(BreedingSolverBackend.Managed, new BreedingSolver().Backend);
        Assert.ThrowsException<ArgumentException>(() => new BreedingSolver(BreedingSolverBackend.Pathwork));
    }

    [TestMethod]
    public void ExplicitEnvironmentSelectionAndOwnedResult()
    {
        _ = NativeSolver();
        var native = BreedingSolver.FromEnvironment();
        Assert.AreEqual(BreedingSolverBackend.Pathwork, native.Backend);
        var swift = "Swift".ToStandardPassive(DB);
        var owned = SolverTestScenario.Owned("Anubis", PalGender.FEMALE, [swift], ivHp: 97);
        var request = Request("Anubis", [owned], [swift]);
        var statuses = new List<SolverStatus>();
        native.StatusUpdated += statuses.Add;
        var result = native.Solve(request, new SolverStateController());
        Assert.IsFalse(result.IsCanceled);
        var rebuilt = result.Results.OfType<OwnedPalReference>().Single();
        Assert.AreSame(owned, rebuilt.UnderlyingInstance);
        Assert.AreEqual(97, rebuilt.IVs.HP.Min);
        Assert.AreEqual(TimeSpan.Zero, rebuilt.BreedingEffort);
        Assert.IsTrue(request.Target.IsSatisfiedBy(rebuilt));
        Assert.AreEqual(SolverPhase.Initializing, statuses.First().CurrentPhase);
        Assert.AreEqual(SolverPhase.Finished, statuses.Last().CurrentPhase);
    }

    [TestMethod]
    public void BreedingAndAttackLoadoutReconstructThroughPublicEntryPoint()
    {
        var native = NativeSolver();
        var child = "Wixen Noct".ToPal(DB);
        var innate = child.Level1ActiveSkills(DB).ToList();
        var attack = DB.ActiveSkills.First(a => a.CanInherit && !innate.Contains(a));
        var noop = DB.ActiveSkills.First(a => !a.CanInherit && !innate.Contains(a));
        var male = SolverTestScenario.Owned("Katress", PalGender.MALE);
        var female = SolverTestScenario.Owned("Wixen", PalGender.FEMALE);
        male.ActiveSkills = [attack];
        female.ActiveSkills = [noop];
        var request = Request(child.Name, [male, female], requiredAttacks: [attack]);
        var result = native.Solve(request, new SolverStateController());
        var rebuilt = result.Results.OfType<BredPalReference>().First();
        Assert.IsTrue(request.Target.IsSatisfiedBy(rebuilt));
        Assert.IsNotNull(rebuilt.MaterializedAttackInheritance);
        CollectionAssert.Contains(rebuilt.MaterializedAttackInheritance.ChildLearnedAttacks.ToList(), attack);
        var managed = new BreedingSolver().Solve(request, new SolverStateController()).Results;
        Assert.AreEqual(managed.Min(r => r.BreedingEffort), result.Results.Min(r => r.BreedingEffort));
    }

    [TestMethod]
    public void WildAndSurgeryReconstruct()
    {
        var native = NativeSolver();
        var wild = Request("Wixen Noct", [SolverTestScenario.Owned("Katress", PalGender.MALE)], wildParent: "Wixen");
        var wildResult = native.Solve(wild, new SolverStateController()).Results;
        Assert.IsTrue(wildResult.OfType<BredPalReference>().Any(r => r.Parent1 is WildPalReference || r.Parent2 is WildPalReference));
        Assert.IsTrue(wildResult.All(wild.Target.IsSatisfiedBy));
        var swift = "Swift".ToStandardPassive(DB);
        var surgery = Request("Anubis", [SolverTestScenario.Owned("Anubis", PalGender.MALE)], [swift], surgery: true);
        var surgicalResult = native.Solve(surgery, new SolverStateController()).Results;
        Assert.IsTrue(surgicalResult.Any(r => r is SurgeryTablePalReference));
        Assert.IsTrue(surgicalResult.All(surgery.Target.IsSatisfiedBy));
        Assert.IsTrue(surgicalResult.All(r => r.TotalCost == swift.SurgeryCost));
    }

    [TestMethod]
    public void TwoSurgeryOperationsCountGoldOnceWithinBudget()
    {
        var native = NativeSolver();
        var passives = DB.SurgeryPassiveSkills.Where(p => p.SurgeryCost > 0).Take(2).ToArray();
        var budget = passives.Sum(p => p.SurgeryCost);
        var owned = SolverTestScenario.Owned("Wixen Noct", PalGender.FEMALE);
        var target = new PalSpecifier
        {
            Pal = owned.Pal,
            RequiredPassives = passives.ToList(),
        };

        foreach (var solver in new[] { new BreedingSolver(), native })
        {
            foreach (var limit in new[] { budget, budget - 1 })
            {
                var settings = SolverTestScenario.Solver([owned],
                    maxBreedingSteps: 0, maxSolverIterations: 1,
                    maxSurgeryCost: limit, allowedSurgeryPassives: passives,
                    trainPals: false).Settings;
                var results = solver.Solve(new BreedingSolverRequest(target, settings),
                    new SolverStateController()).Results;
                if (limit == budget)
                {
                    Assert.IsTrue(results.Count > 0, $"{solver.Backend}: no result at exact budget");
                    Assert.IsTrue(results.All(r => r.TotalCost == budget && target.IsSatisfiedBy(r)));
                }
                else
                {
                    Assert.AreEqual(0, results.Count, $"{solver.Backend}: exceeded surgery budget");
                }
            }
        }
    }

    [TestMethod]
    public void PauseResumeAndCancellationThroughPublicEntryPoint()
    {
        var native = NativeSolver();
        var request = Request("Anubis", [SolverTestScenario.Owned("Anubis", PalGender.MALE)]);
        using var cts = new CancellationTokenSource();
        using var paused = new ManualResetEventSlim();
        var controller = new SolverStateController(cts.Token);
        controller.Pause();
        native.StatusUpdated += status => { if (status.IsPaused) paused.Set(); };
        var task = Task.Run(() => native.Solve(request, controller));
        try
        {
            Assert.IsTrue(paused.Wait(TimeSpan.FromSeconds(20)), "Native callback did not report pause.");
            Assert.IsFalse(task.IsCompleted, "Native search completed while paused.");
            controller.Resume();
            Assert.IsTrue(task.Wait(TimeSpan.FromSeconds(20)));
            Assert.IsFalse(task.Result.IsCanceled);
        }
        finally { cts.Cancel(); controller.Resume(); }

        paused.Reset();
        using var cancel = new CancellationTokenSource();
        var secondController = new SolverStateController(cancel.Token);
        secondController.Pause();
        var secondTask = Task.Run(() => native.Solve(request, secondController));
        try
        {
            Assert.IsTrue(paused.Wait(TimeSpan.FromSeconds(20)));
            cancel.Cancel();
            Assert.IsTrue(secondTask.Wait(TimeSpan.FromSeconds(20)));
            Assert.IsTrue(secondTask.Result.IsCanceled);
            Assert.AreEqual(0, secondTask.Result.Results.Count);
        }
        finally { cancel.Cancel(); secondController.Resume(); }
    }

    [TestMethod]
    public void CallbackExceptionDoesNotPoisonSubsequentSolve()
    {
        var native = NativeSolver();
        var request = Request("Anubis", [SolverTestScenario.Owned("Anubis", PalGender.MALE)]);
        native.StatusUpdated += _ => throw new InvalidOperationException("callback failed");
        var error = Assert.ThrowsException<InvalidOperationException>(() => native.Solve(request, new SolverStateController()));
        Assert.AreEqual("callback failed", error.Message);
        Assert.AreEqual(1, NativeSolver().Solve(request, new SolverStateController()).Results.Count);
    }

    [TestMethod]
    public void UnsupportedCustomPruningIsNotSilentlyIgnored()
    {
        var native = new BreedingSolver(BreedingSolverBackend.Pathwork, "not-loaded.dll");
        var request = Request("Anubis", [], pruning: new ResultPruningPolicy(_ => []));
        var error = Assert.ThrowsException<RustSolverException>(() => native.Solve(request, new SolverStateController()));
        StringAssert.Contains(error.Message, "custom result-pruning");
    }

    [TestMethod]
    public void DiagnosticContextOnMissingDllDoesNotLogOwnedPalDetails()
    {
        var input = SolverTestScenario.Owned("Anubis", PalGender.MALE);
        input.OwnerPlayerId = "synthetic-private-owner-marker";
        var request = Request("Anubis", [input]);
        var native = new BreedingSolver(BreedingSolverBackend.Pathwork,
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "palcalc_solver.dll"));
        var sink = new DiagnosticLogSink();
        var old = Log.Logger;
        using var logger = new LoggerConfiguration().WriteTo.Sink(sink).CreateLogger();
        Log.Logger = logger;
        try
        {
            var ex = Assert.ThrowsException<RustSolverException>(() => native.Solve(request, new SolverStateController()));
            Assert.IsFalse(ex.IsInternalError);
            Assert.AreEqual("Configure", ex.RunContext!.LastPhase);
            Assert.AreEqual(DB.Version, ex.RunContext.DatabaseVersion);
            var logged = sink.Events.Single(e => e.Properties.ContainsKey("RunContext"));
            Assert.AreEqual(LogEventLevel.Warning, logged.Level);
            Assert.IsFalse(logged.RenderMessage().Contains(input.OwnerPlayerId));
        }
        finally { Log.Logger = old; }
    }

    [TestMethod]
    public void InjectedNativeWorkerPanicReachesManagedExceptionAndSerilog()
    {
        if (Environment.GetEnvironmentVariable("PALCALC_PATHWORK_TEST_INJECTION") != "1")
            Assert.Inconclusive("Use an explicitly compiled diagnostic-test-injection DLL, never a production release.");
        var native = NativeSolver();
        var input = SolverTestScenario.Owned("Anubis", PalGender.MALE);
        input.OwnerPlayerId = "__PATHWORK_DIAGNOSTICS_TEST_WORKER_PANIC__";
        var request = Request("Anubis", [input]);
        var sink = new DiagnosticLogSink();
        var old = Log.Logger;
        using var logger = new LoggerConfiguration().WriteTo.Sink(sink).CreateLogger();
        Log.Logger = logger;
        try
        {
            var failure = Assert.ThrowsException<RustSolverException>(() => native.Solve(request, new SolverStateController()));
            Assert.IsTrue(failure.IsInternalError);
            var diag = failure.Diagnostic!;
            Assert.AreEqual("panic", diag.Kind);
            Assert.AreEqual("pcs_solve", diag.Operation);
            StringAssert.Contains(diag.Message, "Injected Pathwork worker panic");
            StringAssert.Contains(diag.Location!, "search.rs");
            Assert.IsFalse(string.IsNullOrWhiteSpace(diag.Backtrace));
            Assert.IsFalse(string.IsNullOrWhiteSpace(diag.Thread));
            Assert.AreEqual(DB.Version, failure.RunContext!.DatabaseVersion);
            Assert.AreEqual(RustGameData.EmbeddedBundleFingerprint, failure.RunContext.DatabaseFingerprint);
            Assert.AreEqual(1u, failure.RunContext.AbiVersion);
            Assert.AreEqual(PathworkAccuracyOptions.Legacy, failure.RunContext.Accuracy);
            Assert.IsFalse(string.IsNullOrWhiteSpace(failure.RunContext.LastPhase));
            var logged = sink.Events.Single(e => e.Properties.ContainsKey("Diagnostic"));
            Assert.AreEqual(LogEventLevel.Error, logged.Level);
            StringAssert.Contains(logged.RenderMessage(), diag.Message);
            Assert.IsFalse(logged.RenderMessage().Contains(input.OwnerPlayerId));

            input.OwnerPlayerId = "solver-test-player";
            Assert.AreEqual(1, native.Solve(request, new SolverStateController()).Results.Count);
        }
        finally { Log.Logger = old; }
    }

    private sealed class DiagnosticLogSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];
        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    [TestMethod]
    public void ReleaseArtifactMatchesManifestAndCurrentPalCalc()
    {
        var manifestPath = Environment.GetEnvironmentVariable("PALCALC_PATHWORK_RELEASE_MANIFEST");
        if (string.IsNullOrWhiteSpace(manifestPath))
            Assert.Inconclusive("Supply PALCALC_PATHWORK_RELEASE_MANIFEST for a pinned release package test.");
        _ = NativeSolver();
        var path = Environment.GetEnvironmentVariable(BreedingSolver.PathworkLibraryEnvironmentVariable)!;
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = manifest.RootElement;
        Assert.AreEqual(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.AreEqual("x86_64-pc-windows-msvc", root.GetProperty("target").GetString());
        var file = root.GetProperty("files").GetProperty("palcalc_solver.dll");
        using (var dll = File.OpenRead(path))
        {
            Assert.AreEqual(file.GetProperty("size").GetInt64(), dll.Length);
            Assert.AreEqual(file.GetProperty("sha256").GetString()!.ToUpperInvariant(),
                Convert.ToHexString(SHA256.HashData(dll)));
        }
        var info = RustSolverLibrary.Inspect(path);
        Assert.AreEqual(root.GetProperty("releaseVersion").GetString(), info.Version);
        Assert.AreEqual(root.GetProperty("abiVersion").GetUInt32(), info.AbiVersion);
        Assert.IsTrue(info.HasBundledData);
        Assert.IsTrue(PathworkAccuracyOptions.Improved.IsSupportedBy(info.AccuracyCapabilities));
        Assert.AreEqual(root.GetProperty("gameData").GetProperty("version").GetString(), info.BundleVersion);
        Assert.AreEqual(root.GetProperty("gameData").GetProperty("fingerprint").GetString()!.ToUpperInvariant(), info.BundleFingerprint!.ToUpperInvariant());
        Assert.AreEqual(DB.Version, info.BundleVersion);
        Assert.AreEqual(RustGameData.EmbeddedBundleFingerprint.ToUpperInvariant(), info.BundleFingerprint.ToUpperInvariant());
    }

    [TestMethod]
    public void BundledDataIdentityAndIndependentHandleLifetime()
    {
        _ = NativeSolver();
        var path = Environment.GetEnvironmentVariable(BreedingSolver.PathworkLibraryEnvironmentVariable)!;
        var info = RustSolverLibrary.Inspect(path);
        if (!info.HasBundledData) Assert.Inconclusive("Requires additive bundled-data capability.");
        Assert.AreEqual(1U, info.AbiVersion);
        RustSolverLibrary.Configure(path);
        using var a = RustGameData.LoadBundled(DB, PalBreedingDB.LoadEmbedded(DB));
        using var b = RustGameData.LoadBundled(DB, PalBreedingDB.LoadEmbedded(DB));
        Assert.AreNotEqual(a.Handle, b.Handle);
        var old = a.Handle;
        a.Dispose();
        Assert.IsFalse(RustSolverLibrary.UnloadGameData(old));
        Assert.IsTrue(b.Handle > 0);
        var anubis = "Anubis".ToPal(DB);
        Assert.AreSame(anubis, b.PalAt(b.IndexOf(anubis)));
    }

    [TestMethod]
    public void CorrectedInheritanceIsExplicitPerRequestAndReconstructs()
    {
        _ = NativeSolver();
        var path = Environment.GetEnvironmentVariable(BreedingSolver.PathworkLibraryEnvironmentVariable)!;
        var info = RustSolverLibrary.Inspect(path);
        if (!PathworkAccuracyOptions.Improved.IsSupportedBy(info.AccuracyCapabilities))
            Assert.Inconclusive("Requires additive corrected inheritance capability.");
        var swift = "Swift".ToStandardPassive(DB);
        var male = SolverTestScenario.Owned("Katress", PalGender.MALE, [swift], ivHp: 100);
        var female = SolverTestScenario.Owned("Wixen", PalGender.FEMALE, [swift], ivHp: 99);
        var request = Request("Wixen Noct", [male, female], requiredPassives: [swift], ivHp: 100);
        var legacy = new BreedingSolver(BreedingSolverBackend.Pathwork, path);
        var initial = legacy.Solve(request, new SolverStateController()).Results.OfType<BredPalReference>().ToList();
        var improved = new BreedingSolver(BreedingSolverBackend.Pathwork, path, PathworkAccuracyOptions.Improved);
        var corrected = improved.Solve(request, new SolverStateController()).Results.OfType<BredPalReference>().ToList();
        Assert.IsTrue(initial.Count > 0);
        Assert.IsTrue(corrected.Count > 0);
        Assert.IsTrue(corrected.All(request.Target.IsSatisfiedBy));
        Assert.IsTrue(corrected.Any(c => initial.All(l => l.IVsProbability != c.IVsProbability)),
            "Corrected IV random-roll probability should differ from the compatibility estimate.");
        var again = legacy.Solve(request, new SolverStateController()).Results.OfType<BredPalReference>().ToList();
        CollectionAssert.AreEquivalent(initial.Select(r => r.IVsProbability).ToList(), again.Select(r => r.IVsProbability).ToList());
    }

    [TestMethod]
    public void NativeHandleReleaseAndUtf8ErrorEnvelope()
    {
        _ = NativeSolver();
        RustSolverLibrary.Configure(Environment.GetEnvironmentVariable(BreedingSolver.PathworkLibraryEnvironmentVariable)!);
        Assert.IsFalse(RustSolverLibrary.EchoJson("{invalid").IsSuccess);
        Assert.IsTrue(RustSolverLibrary.EchoJson("{\"name\":\"アヌビス\"}").IsSuccess);
        using var data = RustGameData.Load(DB, PalBreedingDB.LoadEmbedded(DB));
        var handle = data.Handle;
        Assert.IsTrue(handle > 0);
        data.Dispose();
        Assert.AreEqual(0UL, data.Handle);
        Assert.IsFalse(RustSolverLibrary.UnloadGameData(handle));
    }
}
