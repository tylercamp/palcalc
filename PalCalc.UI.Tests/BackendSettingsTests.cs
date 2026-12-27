using Newtonsoft.Json.Linq;
using PalCalc.Model;
using PalCalc.Solver;
using PalCalc.Solver.Rust;
using PalCalc.UI.Model;
using PalCalc.UI.Persistence.Dto;
using PalCalc.UI.Persistence.Serialization;
using PalCalc.UI.ViewModel.Solver;

namespace PalCalc.UI.Tests;

[TestClass]
public sealed class BackendSettingsTests
{
    private static PathworkLibraryInfo Compatible(string path) =>
        new(path, 1, "test", PathworkAccuracyCapabilities.CorrectedIVs | PathworkAccuracyCapabilities.CorrectedPassives, true, "v29", RustGameData.EmbeddedBundleFingerprint);

    private const string Packaged = @"C:\install\Pathwork\palcalc_solver.dll";

    private static SolverBackendSettingsViewModel Mock(Func<string, PathworkLibraryInfo> inspect, bool installed = true, string version = "v29") =>
        new(inspect, () => version, () => Packaged, path => installed && path == Packaged);

    private static AppSettings RoundTrip(AppSettings value) =>
        AppSettingsJsonSerializer.FromDto(AppSettingsJsonSerializer.FromCurrentJson(
            AppSettingsJsonSerializer.ToJson(AppSettingsJsonSerializer.ToDto(value))));

    [TestMethod]
    public void BackwardCompatibleAbsentSettingsSelectPackagedNativeAutomatically()
    {
        var current = JObject.FromObject(AppSettingsJsonSerializer.ToDto(new AppSettings()));
        current.Remove("BackendSettings");
        var restored = AppSettingsJsonSerializer.FromDto(AppSettingsJsonSerializer.FromCurrentJson(current.ToString()));
        Assert.IsNull(restored.BackendSettings.Backend);
        Assert.IsNull(restored.BackendSettings.CorrectedIVs);
        Assert.IsNull(restored.BackendSettings.CorrectedPassives);

        var vm = Mock(Compatible);
        vm.Load(restored.BackendSettings);
        Assert.IsFalse(vm.ForceClassic);
        Assert.IsTrue(vm.CanRun);
        Assert.AreEqual(BreedingSolverBackend.Pathwork, vm.CreateSolver().Backend);
        Assert.AreEqual(PathworkAccuracyOptions.Legacy, vm.CreateSolver().AccuracyOptions);
        Assert.IsNull(vm.AsModel.Backend);
        Assert.IsNull(vm.AsModel.LibraryPath);
        Assert.IsNull(RoundTrip(new AppSettings { BackendSettings = vm.AsModel }).BackendSettings.Backend);
    }

    [TestMethod]
    public void ClassicOnlyDistributionIsUsableWithoutLoadingNativeAndRemainsAutomatic()
    {
        var vm = Mock(_ => throw new AssertFailedException("No package must not probe a DLL"), installed: false);
        vm.Load(new SolverBackendSettings());
        Assert.IsFalse(vm.ForceClassic);
        Assert.IsTrue(vm.CanRun);
        Assert.AreEqual(BreedingSolverBackend.Managed, vm.CreateSolver().Backend);
        StringAssert.Contains(vm.ValidationStatus, "not installed");
        Assert.IsNull(vm.AsModel.Backend);
        Assert.IsNull(RoundTrip(new AppSettings { BackendSettings = vm.AsModel }).BackendSettings.Backend);
    }

    [TestMethod]
    public void HistoricExplicitClassicChoiceIsPreservedEvenWhenPackagedNativeExists()
    {
        var restored = RoundTrip(new AppSettings { BackendSettings = new SolverBackendSettings
        {
            Backend = BreedingSolverBackend.Managed, CorrectedIVs = false, CorrectedPassives = true,
        } });
        var vm = Mock(_ => throw new AssertFailedException("Explicit Classic must not probe a DLL"));
        vm.Load(restored.BackendSettings);
        Assert.IsTrue(vm.ForceClassic);
        Assert.IsTrue(vm.CanRun);
        Assert.AreEqual(BreedingSolverBackend.Managed, vm.CreateSolver().Backend);
        Assert.AreEqual(BreedingSolverBackend.Managed, vm.AsModel.Backend);
        Assert.AreEqual(false, vm.AsModel.CorrectedIVs);
        Assert.AreEqual(true, vm.AsModel.CorrectedPassives);
    }

    [TestMethod]
    public void PackagedDefaultIsPortableAndExplicitDevelopmentOverrideIsRetained()
    {
        var inspected = new List<string>();
        var vm = new SolverBackendSettingsViewModel(path => { inspected.Add(path); return Compatible(path); },
            () => "v29", () => Packaged, path => path == Packaged);
        vm.Load(new SolverBackendSettings());
        Assert.AreEqual(Packaged, inspected.Single());
        Assert.IsTrue(vm.CanRun);
        Assert.IsNull(vm.AsModel.LibraryPath);

        var relocatedPath = @"C:\install-2\Pathwork\palcalc_solver.dll";
        var relocated = new SolverBackendSettingsViewModel(Compatible, () => "v29", () => relocatedPath, path => path == relocatedPath);
        relocated.Load(vm.AsModel);
        Assert.AreEqual(relocatedPath, relocated.LibraryPath);
        Assert.AreEqual(BreedingSolverBackend.Pathwork, relocated.CreateSolver().Backend);
        Assert.IsNull(relocated.AsModel.LibraryPath);

        var old = new SolverBackendSettings
        {
            Backend = BreedingSolverBackend.Pathwork, LibraryPath = @"C:\custom\palcalc_solver.dll",
            CorrectedIVs = true, CorrectedPassives = false,
        };
        relocated.Load(old);
        Assert.AreEqual(old.LibraryPath, relocated.LibraryPath);
        Assert.AreEqual(old.LibraryPath, relocated.AsModel.LibraryPath);
        Assert.AreEqual(new PathworkAccuracyOptions(true, false), relocated.CreateSolver().AccuracyOptions);
    }

    [TestMethod]
    public void PackagedNativeDefaultValidatesWithoutAnOverride()
    {
        if (Environment.GetEnvironmentVariable("PALCALC_PATHWORK_EXPECT_PACKAGE") != "1")
            Assert.Inconclusive("Build with a staged native release and set PALCALC_PATHWORK_EXPECT_PACKAGE=1.");
        var packaged = Path.Combine(AppContext.BaseDirectory, "Pathwork", "palcalc_solver.dll");
        Assert.IsTrue(File.Exists(packaged), "Native sidecar was not copied to the application output.");
        var vm = new SolverBackendSettingsViewModel();
        vm.Load(new SolverBackendSettings());
        Assert.AreEqual(packaged, vm.LibraryPath);
        Assert.IsNull(vm.AsModel.LibraryPath);
        Assert.IsTrue(vm.CanRun, vm.ValidationStatus);
        var selected = vm.CreateSolver();
        Assert.AreEqual(BreedingSolverBackend.Pathwork, selected.Backend);
        Assert.AreEqual(PathworkAccuracyOptions.Legacy, selected.AccuracyOptions);

        // Exercise the actual packaged backend chosen by the view model, with
        // the same UI-produced request and existing fixed-plan result as Classic.
        var controls = new SolverControlsViewModel(null, null, null, null, null)
        {
            MaxBreedingSteps = 1, MaxSolverIterations = 2, MaxWildPals = 0,
            MaxInputIrrelevantPassives = 2, MaxBredIrrelevantPassives = 1, MaxThreads = 1,
        };
        var db = PalDB.LoadEmbedded();
        var lamball = db.Pals.Single(p => p.Name == "Lamball");
        var swift = db.StandardPassiveSkillsByName["Swift"];
        var runner = db.StandardPassiveSkillsByName["Runner"];
        PalInstance Owned(PalGender gender, PassiveSkill passive, int index) => new()
        {
            Pal = lamball, Gender = gender, Level = 1, PassiveSkills = [passive],
            ActiveSkills = [], EquippedActiveSkills = [], OwnerPlayerId = "test",
            Location = new PalLocation { Type = LocationType.Palbox, Index = index, ContainerId = "test" },
        };
        var target = new PalSpecifier { Pal = lamball, RequiredPassives = [swift, runner] };
        var request = new BreedingSolverRequest(target, controls.ConfiguredSolverSettings(new GameSettings(),
            [Owned(PalGender.MALE, swift, 0), Owned(PalGender.FEMALE, runner, 1)]));
        var nativeResult = selected.Solve(request, new SolverStateController());
        Assert.IsFalse(nativeResult.IsCanceled);
        Assert.IsTrue(nativeResult.Results.Count > 0);
        Assert.IsTrue(nativeResult.Results.All(target.IsSatisfiedBy));
        vm.ForceClassic = true;
        Assert.AreEqual(BreedingSolverBackend.Managed, vm.CreateSolver().Backend);
        var classicResult = vm.CreateSolver().Solve(request, new SolverStateController());
        Assert.IsFalse(classicResult.IsCanceled);
        Assert.AreEqual(classicResult.Results.Min(result => result.BreedingEffort),
            nativeResult.Results.Min(result => result.BreedingEffort));
        vm.ForceClassic = false;
        Assert.AreEqual(BreedingSolverBackend.Pathwork, vm.CreateSolver().Backend);
    }

    [TestMethod]
    public void HistoricDevelopmentFlagsRoundTripAndQueuedSolverIsIndependent()
    {
        var vm = Mock(Compatible);
        vm.Load(new SolverBackendSettings { Backend = BreedingSolverBackend.Pathwork, LibraryPath = @"C:\test\pathwork.dll",
            CorrectedIVs = true, CorrectedPassives = true });
        Assert.IsTrue(vm.CanRun);
        var selected = vm.CreateSolver();
        var restored = RoundTrip(new AppSettings { BackendSettings = vm.AsModel });
        Assert.AreEqual(BreedingSolverBackend.Pathwork, restored.BackendSettings.Backend);
        Assert.AreEqual(@"C:\test\pathwork.dll", restored.BackendSettings.LibraryPath);
        Assert.AreEqual(true, restored.BackendSettings.CorrectedIVs);
        Assert.AreEqual(true, restored.BackendSettings.CorrectedPassives);
        vm.ForceClassic = true;
        Assert.AreEqual(BreedingSolverBackend.Managed, vm.CreateSolver().Backend);
        Assert.AreEqual(PathworkAccuracyOptions.Improved, selected.AccuracyOptions);
        Assert.AreEqual(BreedingSolverBackend.Pathwork, selected.Backend);
        vm.ForceClassic = false;
        Assert.AreEqual(PathworkAccuracyOptions.Improved, vm.CreateSolver().AccuracyOptions);
    }

    [TestMethod]
    public void PartialPackageAndBadDllAreBlockedUntilUserExplicitlyChoosesClassic()
    {
        var manifest = Path.Combine(Path.GetDirectoryName(Packaged)!, "release-manifest.json");
        var partial = new SolverBackendSettingsViewModel(_ => throw new RustSolverException("DLL missing"),
            () => "v29", () => Packaged, path => path == manifest);
        partial.Load(new SolverBackendSettings());
        Assert.IsFalse(partial.CanRun);
        StringAssert.Contains(partial.ValidationStatus, "DLL missing");
        Assert.ThrowsExactly<RustSolverException>(() => partial.CreateSolver());
        partial.ForceClassic = true;
        Assert.AreEqual(BreedingSolverBackend.Managed, partial.CreateSolver().Backend);
        partial.ForceClassic = false;
        Assert.IsFalse(partial.CanRun);
        Assert.IsNull(partial.AsModel.Backend);

        var invalid = Mock(_ => throw new RustSolverException("ABI mismatch"));
        invalid.Load(new SolverBackendSettings());
        Assert.IsFalse(invalid.CanRun);
        StringAssert.Contains(invalid.ValidationStatus, "ABI mismatch");
        Assert.ThrowsExactly<RustSolverException>(() => invalid.CreateSolver());
    }

    [TestMethod]
    public void OlderAbiOneWithoutBundleAllowedOnlyForExplicitDevelopmentOverride()
    {
        var vm = Mock(path => new PathworkLibraryInfo(path, 1, "old", PathworkAccuracyCapabilities.None));
        vm.Load(new SolverBackendSettings());
        Assert.IsFalse(vm.CanRun);
        StringAssert.Contains(vm.ValidationStatus, "lacks bundled data");
        vm.Load(new SolverBackendSettings { Backend = BreedingSolverBackend.Pathwork, LibraryPath = @"C:\test\old.dll" });
        Assert.IsTrue(vm.CanRun);
        Assert.AreEqual(PathworkAccuracyOptions.Legacy, vm.CreateSolver().AccuracyOptions);
        vm.Load(new SolverBackendSettings { Backend = BreedingSolverBackend.Pathwork, LibraryPath = @"C:\test\old.dll", CorrectedIVs = true });
        Assert.IsFalse(vm.CanRun);
        Assert.ThrowsExactly<RustSolverException>(() => vm.CreateSolver());
        vm.ForceClassic = true;
        Assert.IsTrue(vm.CanRun);
    }

    [TestMethod]
    public void VersionOrFingerprintMismatchBlocksNative()
    {
        var future = Mock(Compatible, version: "future");
        future.Load(new SolverBackendSettings());
        Assert.IsFalse(future.CanRun);
        StringAssert.Contains(future.ValidationStatus, "does not match");
        future.ForceClassic = true;
        Assert.AreEqual(BreedingSolverBackend.Managed, future.CreateSolver().Backend);

        var mismatched = Mock(path => Compatible(path) with { BundleFingerprint = "0000000000000000" });
        mismatched.Load(new SolverBackendSettings());
        Assert.IsFalse(mismatched.CanRun);
        Assert.ThrowsExactly<RustSolverException>(() => mismatched.CreateSolver());
    }

    [TestMethod]
    public void ExistingSolverSettingsStillRoundTripAndMapWithoutBackendSpecificChanges()
    {
        var db = PalDB.LoadEmbedded();
        var bannedBred = db.Pals.First();
        var bannedWild = db.Pals.Skip(1).First();
        var bannedSurgery = db.SurgeryPassiveSkills.First();
        var original = new SerializableSolverSettings
        {
            MaxBreedingSteps = 7, MaxSolverIterations = 9, MaxWildPals = 2,
            MaxInputIrrelevantPassives = 4, MaxBredIrrelevantPassives = 1, MaxThreads = 1,
            MaxGoldCost = 12345, SkipSurgerySearch = true, UseGenderReversers = true,
            AllowSpecialCakesForPassives = true,
            BannedBredPalInternalNames = [bannedBred.InternalName],
            BannedWildPalInternalNames = [bannedWild.InternalName],
            BannedSurgeryPassiveInternalNames = [bannedSurgery.InternalName],
        };
        var restored = RoundTrip(new AppSettings { SolverSettings = original });
        var controls = new SolverControlsViewModel(null, null, null, null, null);
        controls.CopyFrom(restored.SolverSettings);
        var game = new GameSettings
        {
            BreedingTime = TimeSpan.FromMinutes(3), MassiveEggIncubationTime = TimeSpan.FromMinutes(4),
            MultipleBreedingFarms = true, MultipleIncubators = false,
        };
        var owned = new PalInstance { Pal = bannedBred, Gender = PalGender.MALE, Level = 1, PassiveSkills = [], ActiveSkills = [] };
        var mapped = controls.ConfiguredSolverSettings(game, [owned]);
        Assert.AreSame(game, mapped.GameSettings);
        Assert.AreSame(db, mapped.DB);
        Assert.AreSame(owned, mapped.OwnedPals.Single());
        Assert.AreEqual(7, mapped.MaxBreedingSteps);
        Assert.AreEqual(9, mapped.MaxSolverIterations);
        Assert.AreEqual(2, mapped.MaxWildPals);
        Assert.AreEqual(4, mapped.MaxInputIrrelevantPassives);
        Assert.AreEqual(1, mapped.MaxBredIrrelevantPassives);
        Assert.AreEqual(1, mapped.MaxThreads);
        Assert.AreEqual(12345, mapped.MaxSurgeryCost);
        Assert.IsTrue(mapped.SkipSurgeryPassivesDuringSearch);
        Assert.IsTrue(mapped.UseGenderReversers);
        Assert.AreEqual(SpecialCakePolicy.AttacksAndPassives, mapped.SpecialCakePolicy);
        Assert.IsTrue(mapped.TrainPals);
        Assert.AreEqual(TimeSpan.MaxValue, mapped.MaxEffort);
        Assert.AreEqual(bannedBred, mapped.BannedBredPals.Single());
        Assert.IsFalse(mapped.AllowedWildPals.Contains(bannedWild));
        Assert.IsFalse(mapped.SurgeryPassives.Contains(bannedSurgery));
    }

    [TestMethod]
    public void ResultSnapshotRetainsAccuracyButNotLocalLibraryPath()
    {
        var settings = new SerializableSolverSettings
        {
            ExecutionBackend = BreedingSolverBackend.Pathwork,
            ExecutionAccuracy = new(true, false)
        };
        var snapshot = JObject.FromObject(ResultJsonSerializer.ToDto(settings));
        Assert.IsNull(snapshot["LibraryPath"]);
        var restored = ResultJsonSerializer.FromDto(snapshot.ToObject<SolverSettingsSnapshotDto>()!, PalDB.LoadEmbedded());
        Assert.AreEqual(BreedingSolverBackend.Pathwork, restored.ExecutionBackend);
        Assert.AreEqual(new PathworkAccuracyOptions(true, false), restored.ExecutionAccuracy);
        snapshot.Remove("ExecutionBackend");
        snapshot.Remove("CorrectedIVs");
        snapshot.Remove("CorrectedPassives");
        restored = ResultJsonSerializer.FromDto(snapshot.ToObject<SolverSettingsSnapshotDto>()!, PalDB.LoadEmbedded());
        Assert.IsNull(restored.ExecutionBackend);
        Assert.IsNull(restored.ExecutionAccuracy);
    }
}
