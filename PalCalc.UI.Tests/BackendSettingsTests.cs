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

    [TestMethod]
    public void BackwardCompatibleSettingsDefaultToClassic()
    {
        var current = JObject.FromObject(AppSettingsJsonSerializer.ToDto(new AppSettings()));
        current.Remove("BackendSettings");
        var restored = AppSettingsJsonSerializer.FromDto(AppSettingsJsonSerializer.FromCurrentJson(current.ToString()));
        Assert.AreEqual(BreedingSolverBackend.Managed, restored.BackendSettings.Backend);
        Assert.IsFalse(restored.BackendSettings.CorrectedIVs);

        var vm = new SolverBackendSettingsViewModel(_ => throw new AssertFailedException("Classic must not load a DLL"));
        vm.Load(restored.BackendSettings);
        Assert.IsTrue(vm.UseClassic);
        Assert.IsTrue(vm.CanRun);
        Assert.AreEqual(BreedingSolverBackend.Managed, vm.CreateSolver().Backend);
    }

    [TestMethod]
    public void PackagedDefaultIsPortableAndExplicitOverrideIsRetained()
    {
        var inspected = new List<string>();
        var vm = new SolverBackendSettingsViewModel(path => { inspected.Add(path); return Compatible(path); },
            () => "v29", () => @"C:\install-1\Pathwork\palcalc_solver.dll");
        vm.Load(new SolverBackendSettings()); // Classic must not probe a native file.
        Assert.IsEmpty(inspected);
        Assert.IsNull(vm.AsModel.LibraryPath);
        vm.UsePathwork = true;
        Assert.AreEqual(@"C:\install-1\Pathwork\palcalc_solver.dll", inspected.Single());
        Assert.IsTrue(vm.CanRun);
        Assert.IsNull(vm.AsModel.LibraryPath);

        var relocated = new SolverBackendSettingsViewModel(Compatible, () => "v29",
            () => @"C:\install-2\Pathwork\palcalc_solver.dll");
        relocated.Load(vm.AsModel);
        Assert.AreEqual(@"C:\install-2\Pathwork\palcalc_solver.dll", relocated.LibraryPath);
        Assert.IsTrue(relocated.CanRun);

        relocated.LibraryPath = @"C:\custom\palcalc_solver.dll";
        Assert.AreEqual(@"C:\custom\palcalc_solver.dll", relocated.AsModel.LibraryPath);
        Assert.IsFalse(relocated.CanRun);
        relocated.ValidateLibrary();
        Assert.IsTrue(relocated.CanRun);

        relocated.LibraryPath = "";
        Assert.AreEqual(@"C:\install-2\Pathwork\palcalc_solver.dll", relocated.LibraryPath);
        Assert.IsNull(relocated.AsModel.LibraryPath);
        Assert.IsTrue(relocated.CanRun);
    }

    [TestMethod]
    public void PackagedNativeDefaultValidatesWithoutAnOverride()
    {
        if (Environment.GetEnvironmentVariable("PALCALC_PATHWORK_EXPECT_PACKAGE") != "1")
            Assert.Inconclusive("Build with a staged native release and set PALCALC_PATHWORK_EXPECT_PACKAGE=1.");
        var packaged = Path.Combine(AppContext.BaseDirectory, "Pathwork", "palcalc_solver.dll");
        Assert.IsTrue(File.Exists(packaged), "Native sidecar was not copied to the application output.");
        var vm = new SolverBackendSettingsViewModel();
        vm.Load(new SolverBackendSettings { Backend = BreedingSolverBackend.Pathwork });
        Assert.AreEqual(packaged, vm.LibraryPath);
        Assert.IsNull(vm.AsModel.LibraryPath);
        Assert.IsTrue(vm.CanRun, vm.ValidationStatus);
        Assert.IsTrue(vm.CanUseImproved, vm.ValidationStatus);
        Assert.AreEqual(BreedingSolverBackend.Pathwork, vm.CreateSolver().Backend);
    }

    [TestMethod]
    public void SettingsRoundTripAndQueuedSolverIsAnIndependentSnapshot()
    {
        var vm = new SolverBackendSettingsViewModel(Compatible, () => "v29");
        vm.Load(new SolverBackendSettings { Backend = BreedingSolverBackend.Pathwork, LibraryPath = @"C:\test\pathwork.dll" });
        Assert.IsTrue(vm.CanRun);
        vm.ImprovedPreset = true;
        Assert.IsTrue(vm.CorrectedIVs && vm.CorrectedPassives);
        var selected = vm.CreateSolver();
        var model = new AppSettings { BackendSettings = vm.AsModel };
        var restored = AppSettingsJsonSerializer.FromDto(AppSettingsJsonSerializer.FromCurrentJson(
            AppSettingsJsonSerializer.ToJson(AppSettingsJsonSerializer.ToDto(model))));
        Assert.AreEqual(BreedingSolverBackend.Pathwork, restored.BackendSettings.Backend);
        Assert.AreEqual(@"C:\test\pathwork.dll", restored.BackendSettings.LibraryPath);
        Assert.IsTrue(restored.BackendSettings.CorrectedIVs && restored.BackendSettings.CorrectedPassives);
        vm.CorrectedPassives = false;
        Assert.IsTrue(vm.IsCustomPreset);
        vm.UseClassic = true;
        Assert.AreEqual(PathworkAccuracyOptions.Improved, selected.AccuracyOptions);
        Assert.AreEqual(BreedingSolverBackend.Pathwork, selected.Backend);
        Assert.AreEqual(BreedingSolverBackend.Managed, vm.CreateSolver().Backend);
    }

    [TestMethod]
    public void InvalidAndLegacyDllsDoNotSilentlyChangeMechanics()
    {
        var vm = new SolverBackendSettingsViewModel(path =>
            path == "missing" ? throw new RustSolverException("missing") :
            new PathworkLibraryInfo(path, 1, "old", PathworkAccuracyCapabilities.None), () => "v29");
        vm.Load(new SolverBackendSettings { Backend = BreedingSolverBackend.Pathwork, LibraryPath = "missing" });
        Assert.IsFalse(vm.CanRun);
        StringAssert.Contains(vm.ValidationStatus, "missing");
        vm.LibraryPath = "old";
        Assert.IsFalse(vm.CanRun); // path edits invalidate the probe
        vm.ValidateLibrary();
        Assert.IsTrue(vm.CanRun);
        Assert.IsFalse(vm.CanUseImproved);
        vm.Load(new SolverBackendSettings { Backend = BreedingSolverBackend.Pathwork, LibraryPath = "old", CorrectedIVs = true });
        Assert.IsFalse(vm.CanRun);
        Assert.ThrowsExactly<RustSolverException>(() => vm.CreateSolver());
        vm.LegacyPreset = true;
        Assert.IsTrue(vm.CanRun);
        vm.UseClassic = true;
        Assert.IsTrue(vm.CanRun);
    }

    [TestMethod]
    public void UnverifiedDatabaseDisablesCorrectedOptions()
    {
        var vm = new SolverBackendSettingsViewModel(Compatible, () => "future");
        vm.Load(new SolverBackendSettings { Backend = BreedingSolverBackend.Pathwork, LibraryPath = "mock", CorrectedIVs = true });
        Assert.IsFalse(vm.CanUseCorrectedIVs);
        Assert.IsFalse(vm.CanRun);
        vm.LegacyPreset = true;
        Assert.IsFalse(vm.CanRun); // mismatch is a dataset problem, not an accuracy option.
        vm.UseClassic = true;
        Assert.IsTrue(vm.CanRun);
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
