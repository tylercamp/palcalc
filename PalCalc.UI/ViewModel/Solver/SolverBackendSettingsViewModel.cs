using CommunityToolkit.Mvvm.ComponentModel;
using PalCalc.Model;
using PalCalc.Solver;
using PalCalc.Solver.Rust;
using PalCalc.UI.Model;
using System;
using System.IO;

namespace PalCalc.UI.ViewModel.Solver
{
    /// <summary>Machine-local troubleshooting preference; a queued job receives an immutable solver snapshot.</summary>
    public sealed class SolverBackendSettingsViewModel : ObservableObject
    {
        private readonly Func<string, PathworkLibraryInfo> inspect;
        private readonly Func<string> dataVersion;
        private readonly Func<string, bool> fileExists;
        private readonly string defaultLibraryPath;
        private readonly bool developerDefault;
        private BreedingSolverBackend? preferredBackend;
        private BreedingSolverBackend selectedBackend;
        private string libraryPathOverride;
        private bool? correctedIVs;
        private bool? correctedPassives;
        private PathworkLibraryInfo libraryInfo;
        private string validationError;

        public SolverBackendSettingsViewModel(Func<string, PathworkLibraryInfo> inspect = null, Func<string> dataVersion = null,
            Func<string> defaultLibrary = null, Func<string, bool> fileExists = null)
        {
            this.inspect = inspect ?? RustSolverLibrary.Inspect;
            this.dataVersion = dataVersion ?? (() => PalDB.LoadEmbedded().Version);
            this.fileExists = fileExists ?? File.Exists;
            defaultLibraryPath = (defaultLibrary ?? DefaultLibraryPath)();
            developerDefault = defaultLibrary == null && !string.Equals(defaultLibraryPath, PackagedLibraryPath(), StringComparison.OrdinalIgnoreCase);
        }

        public event Action ConfigurationChanged;

        // This is an explicit preference, not the currently active backend. A Classic-only
        // distribution stays usable with the box unchecked, then automatically uses a
        // matching native sidecar if one is installed in a later release.
        public bool ForceClassic
        {
            get => preferredBackend == BreedingSolverBackend.Managed;
            set
            {
                if (ForceClassic == value) return;
                preferredBackend = value ? BreedingSolverBackend.Managed : null;
                ResolveBackend(validate: true);
                ConfigurationChanged?.Invoke();
            }
        }

        private static string PackagedLibraryPath() => Path.Combine(AppContext.BaseDirectory, "Pathwork", "palcalc_solver.dll");
        private static string ManifestPath(string libraryPath) => Path.Combine(Path.GetDirectoryName(libraryPath) ?? "", "release-manifest.json");

        // Never search the working directory or PATH. A developer's environment
        // override remains possible when no release sidecar is installed. A partial
        // package takes precedence so a missing release DLL is reported.
        internal static string DefaultLibraryPath()
        {
            var bundled = PackagedLibraryPath();
            if (File.Exists(bundled) || File.Exists(ManifestPath(bundled))) return bundled;
            var environment = Environment.GetEnvironmentVariable(BreedingSolver.PathworkLibraryEnvironmentVariable);
            return string.IsNullOrWhiteSpace(environment) ? bundled : environment.Trim();
        }

        public string LibraryPath => libraryPathOverride ?? defaultLibraryPath;

        // Fixed release policy, not a player-facing accuracy choice. The corrected
        // models are explicit development options pending wider paired validation.
        private PathworkAccuracyOptions Accuracy => new(
            correctedIVs ?? PathworkAccuracyOptions.Legacy.CorrectedIVs,
            correctedPassives ?? PathworkAccuracyOptions.Legacy.CorrectedPassives);

        private bool DeveloperLibrary => libraryPathOverride != null || developerDefault;

        private bool NativeExpected => preferredBackend == BreedingSolverBackend.Pathwork || DeveloperLibrary
            || fileExists(LibraryPath) || fileExists(ManifestPath(LibraryPath));

        // The distributed release must supply its own versioned data; a developer's
        // explicit old ABI 1 override may still use the original upload bridge.
        private bool CompatibleBundle => libraryInfo != null && (libraryInfo.HasBundledData
            ? libraryInfo.BundleVersion == dataVersion()
                && string.Equals(libraryInfo.BundleFingerprint, RustGameData.EmbeddedBundleFingerprint, StringComparison.OrdinalIgnoreCase)
            : DeveloperLibrary);

        public bool CanRun => selectedBackend == BreedingSolverBackend.Managed || (CompatibleBundle
            && Accuracy.IsSupportedBy(libraryInfo.AccuracyCapabilities));

        public string ValidationStatus
        {
            get
            {
                if (ForceClassic) return "Classic solver selected for troubleshooting.";
                if (selectedBackend == BreedingSolverBackend.Managed) return "Classic solver (native package not installed).";
                if (libraryInfo == null)
                    return (validationError ?? "Native solver has not been validated.") + " Use Classic for troubleshooting.";
                var version = $"Pathwork {libraryInfo.Version} (ABI {libraryInfo.AbiVersion})";
                if (!CompatibleBundle)
                    return version + (!libraryInfo.HasBundledData
                        ? " - native package lacks bundled data."
                        : $" - bundle {libraryInfo.BundleVersion}/{libraryInfo.BundleFingerprint} does not match PalCalc database {dataVersion()}/{RustGameData.EmbeddedBundleFingerprint}.")
                        + " Use Classic for troubleshooting.";
                if (!Accuracy.IsSupportedBy(libraryInfo.AccuracyCapabilities))
                    return version + " - configured development accuracy options are unavailable. Use Classic for troubleshooting.";
                return version + " - ready.";
            }
        }

        private void ResolveBackend(bool validate)
        {
            selectedBackend = !ForceClassic && NativeExpected ? BreedingSolverBackend.Pathwork : BreedingSolverBackend.Managed;
            libraryInfo = null;
            validationError = null;
            if (validate && selectedBackend == BreedingSolverBackend.Pathwork)
            {
                try
                {
                    libraryInfo = inspect(LibraryPath);
                }
                catch (RustSolverException e)
                {
                    validationError = e.IsInternalError ? e.Message + " Export CRASHLOG.zip from the Help menu for support." : e.Message;
                }
            }

            OnPropertyChanged(nameof(ForceClassic));
            OnPropertyChanged(nameof(LibraryPath));
            OnPropertyChanged(nameof(ValidationStatus));
            OnPropertyChanged(nameof(CanRun));
        }

        public SolverBackendSettings AsModel => new()
        {
            Backend = preferredBackend,
            LibraryPath = libraryPathOverride,
            CorrectedIVs = correctedIVs,
            CorrectedPassives = correctedPassives,
        };

        public void Load(SolverBackendSettings model, bool validate = true)
        {
            model ??= new SolverBackendSettings();
            preferredBackend = model.Backend is { } backend && Enum.IsDefined(backend) ? backend : null;
            libraryPathOverride = string.IsNullOrWhiteSpace(model.LibraryPath) ? null : model.LibraryPath;
            correctedIVs = model.CorrectedIVs;
            correctedPassives = model.CorrectedPassives;
            ResolveBackend(validate);
        }

        public BreedingSolver CreateSolver()
        {
            if (!CanRun) throw new RustSolverException(ValidationStatus);
            return selectedBackend == BreedingSolverBackend.Managed ? new BreedingSolver()
                : new BreedingSolver(BreedingSolverBackend.Pathwork, LibraryPath, Accuracy);
        }
    }
}
