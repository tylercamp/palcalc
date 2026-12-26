using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using PalCalc.Model;
using PalCalc.Solver;
using PalCalc.Solver.Rust;
using PalCalc.UI.Model;
using System;

namespace PalCalc.UI.ViewModel.Solver
{
    /// <summary>Machine-local solver choice. A running job takes an immutable snapshot.</summary>
    public sealed class SolverBackendSettingsViewModel : ObservableObject
    {
        private readonly Func<string, PathworkLibraryInfo> inspect;
        private readonly Func<string> dataVersion;
        private BreedingSolverBackend backend;
        private string libraryPath;
        private PathworkAccuracyOptions accuracy = PathworkAccuracyOptions.Legacy;
        private PathworkLibraryInfo libraryInfo;
        private string validationError;

        public SolverBackendSettingsViewModel(Func<string, PathworkLibraryInfo> inspect = null, Func<string> dataVersion = null)
        {
            this.inspect = inspect ?? RustSolverLibrary.Inspect;
            this.dataVersion = dataVersion ?? (() => PalDB.LoadEmbedded().Version);
            ValidateLibraryCommand = new RelayCommand(ValidateLibrary);
            BrowseLibraryCommand = new RelayCommand(() =>
            {
                var dialog = new OpenFileDialog()
                {
                    Title = "Choose a trusted Pathwork solver DLL",
                    Filter = "Native solver DLL (*.dll)|*.dll",
                    CheckFileExists = true,
                };
                if (dialog.ShowDialog(App.Current.MainWindow) == true)
                {
                    LibraryPath = dialog.FileName;
                    ValidateLibrary();
                }
            });
        }

        public event Action ConfigurationChanged;

        public IRelayCommand BrowseLibraryCommand { get; }
        public IRelayCommand ValidateLibraryCommand { get; }

        public bool UseClassic
        {
            get => backend == BreedingSolverBackend.Managed;
            set { if (value) SetBackend(BreedingSolverBackend.Managed); }
        }

        public bool UsePathwork
        {
            get => backend == BreedingSolverBackend.Pathwork;
            set { if (value) SetBackend(BreedingSolverBackend.Pathwork); }
        }

        private void SetBackend(BreedingSolverBackend value)
        {
            if (backend == value) return;
            backend = value;
            if (UsePathwork) ValidateLibrary();
            NotifyState();
            ConfigurationChanged?.Invoke();
        }

        public string LibraryPath
        {
            get => libraryPath;
            set
            {
                var path = value?.Trim();
                if (libraryPath == path) return;
                libraryPath = path;
                libraryInfo = null;
                validationError = null;
                NotifyState();
                ConfigurationChanged?.Invoke();
            }
        }

        public string ValidationStatus
        {
            get
            {
                if (!UsePathwork) return "Classic selected. No native DLL required.";
                if (libraryInfo == null) return validationError ?? "Choose a trusted DLL and validate it.";
                var version = $"Pathwork {libraryInfo.Version} (ABI {libraryInfo.AbiVersion}, {(libraryInfo.HasBundledData ? "bundled data" : "legacy data bridge")})";
                if (!accuracy.IsSupportedBy(libraryInfo.AccuracyCapabilities))
                    return version + " — selected accuracy options are unavailable. Choose Legacy-compatible or another DLL.";
                if (!CompatibleBundle)
                    return version + $" — bundle {libraryInfo.BundleVersion} does not match PalCalc database {dataVersion()}. Select a matching DLL or Classic.";
                return version + " — ready.";
            }
        }

        private bool CompatibleBundle => libraryInfo != null && (!libraryInfo.HasBundledData
            || (libraryInfo.BundleVersion == dataVersion()
                && string.Equals(libraryInfo.BundleFingerprint, RustGameData.EmbeddedBundleFingerprint, StringComparison.OrdinalIgnoreCase)));
        public bool CanRun => UseClassic || (libraryInfo != null
            && accuracy.IsSupportedBy(libraryInfo.AccuracyCapabilities)
            && CompatibleBundle);
        public bool CanUseCorrectedIVs => UsePathwork && libraryInfo != null
            && libraryInfo.AccuracyCapabilities.HasFlag(PathworkAccuracyCapabilities.CorrectedIVs)
            && CompatibleBundle;
        public bool CanUseCorrectedPassives => UsePathwork && libraryInfo != null
            && libraryInfo.AccuracyCapabilities.HasFlag(PathworkAccuracyCapabilities.CorrectedPassives)
            && CompatibleBundle;
        public bool CanUseImproved => CanUseCorrectedIVs && CanUseCorrectedPassives;

        // Presets map directly onto the fine-grained options; there is no separate
        // stored preset whose flags could drift out of sync.
        public bool LegacyPreset
        {
            get => accuracy.IsLegacy;
            set { if (value) SetAccuracy(PathworkAccuracyOptions.Legacy); }
        }

        public bool ImprovedPreset
        {
            get => accuracy == PathworkAccuracyOptions.Improved;
            set { if (value && CanUseImproved) SetAccuracy(PathworkAccuracyOptions.Improved); }
        }

        public bool IsCustomPreset => !LegacyPreset && !ImprovedPreset;

        public bool CorrectedIVs
        {
            get => accuracy.CorrectedIVs;
            set { if (!value || CanUseCorrectedIVs) SetAccuracy(accuracy with { CorrectedIVs = value }); }
        }

        public bool CorrectedPassives
        {
            get => accuracy.CorrectedPassives;
            set { if (!value || CanUseCorrectedPassives) SetAccuracy(accuracy with { CorrectedPassives = value }); }
        }

        private void SetAccuracy(PathworkAccuracyOptions value)
        {
            if (accuracy == value) return;
            accuracy = value;
            NotifyState();
            ConfigurationChanged?.Invoke();
        }

        public void ValidateLibrary()
        {
            libraryInfo = null;
            validationError = null;
            if (UsePathwork)
            {
                try
                {
                    libraryInfo = inspect(libraryPath);
                }
                catch (RustSolverException e)
                {
                    validationError = e.Message;
                }
            }
            NotifyState();
        }

        private void NotifyState()
        {
            OnPropertyChanged(nameof(UseClassic));
            OnPropertyChanged(nameof(UsePathwork));
            OnPropertyChanged(nameof(LibraryPath));
            OnPropertyChanged(nameof(ValidationStatus));
            OnPropertyChanged(nameof(CanRun));
            OnPropertyChanged(nameof(CanUseCorrectedIVs));
            OnPropertyChanged(nameof(CanUseCorrectedPassives));
            OnPropertyChanged(nameof(CanUseImproved));
            OnPropertyChanged(nameof(LegacyPreset));
            OnPropertyChanged(nameof(ImprovedPreset));
            OnPropertyChanged(nameof(IsCustomPreset));
            OnPropertyChanged(nameof(CorrectedIVs));
            OnPropertyChanged(nameof(CorrectedPassives));
        }

        public SolverBackendSettings AsModel => new()
        {
            Backend = backend,
            LibraryPath = libraryPath,
            CorrectedIVs = accuracy.CorrectedIVs,
            CorrectedPassives = accuracy.CorrectedPassives,
        };

        public void Load(SolverBackendSettings model, bool validate = true)
        {
            model ??= new SolverBackendSettings();
            backend = Enum.IsDefined(model.Backend) ? model.Backend : BreedingSolverBackend.Managed;
            // Existing developers may still launch with the old path variable;
            // suggest its location but never override the user's chosen backend.
            libraryPath = model.LibraryPath ?? Environment.GetEnvironmentVariable(BreedingSolver.PathworkLibraryEnvironmentVariable);
            accuracy = new PathworkAccuracyOptions(model.CorrectedIVs, model.CorrectedPassives);
            libraryInfo = null;
            validationError = null;
            if (validate && UsePathwork) ValidateLibrary();
            else NotifyState();
        }

        public BreedingSolver CreateSolver()
        {
            if (!CanRun) throw new RustSolverException(ValidationStatus);
            return UseClassic ? new BreedingSolver()
                : new BreedingSolver(BreedingSolverBackend.Pathwork, libraryPath, accuracy);
        }
    }
}
