using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using PalCalc.SaveReader;
using PalCalc.SaveReader.SaveFile;
using PalCalc.UI.Localization;
using PalCalc.UI.Model;
using PalCalc.UI.Model.CSV;
using PalCalc.UI.View;
using PalCalc.UI.View.Inspector;
using PalCalc.UI.ViewModel.Inspector;
using PalCalc.UI.ViewModel.Mapped;
using PalCalc.UI.ViewModel.Mapped.Saves;
using PalCalc.UI.ViewModel.SaveSelection;
using Serilog;
using Serilog.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

using AdonisMessageBox = AdonisUI.Controls.MessageBox;

namespace PalCalc.UI.ViewModel
{
    internal partial class CommonSaveOperationsViewModel : ObservableObject
    {
        private static ILogger logger = Log.ForContext<CommonSaveOperationsViewModel>();

        private readonly IRelayCommand navigateSaveSelectionPageCommand;
        private readonly SavesCollectionViewModel selectedLocation;
        private readonly SaveGameViewModel selectedSave;

        public CommonSaveOperationsViewModel(
            IRelayCommand navigateSaveSelectionPageCommand,
            SavesCollectionViewModel selectedLocation,
            SaveGameViewModel selectedSave
        )
        {
            this.navigateSaveSelectionPageCommand = navigateSaveSelectionPageCommand;
            this.selectedLocation = selectedLocation;
            this.selectedSave = selectedSave;

            if (selectedSave != null)
            {
                PropertyChangedEventManager.AddHandler(
                    selectedSave,
                    SelectedSave_PropertyChanged,
                    nameof(SaveGameViewModel.IsValid)
                );
            }
        }

        public static CommonSaveOperationsViewModel DesignerInstance { get; } = new CommonSaveOperationsViewModel(null, null, null);

        public CommonSaveOperationsViewModel WithNavigateCondition(Func<bool> condition)
        {
            if (navigateSaveSelectionPageCommand == null)
                return this; // no command to augment

            var newCommand = new RelayCommand(
                () => navigateSaveSelectionPageCommand.Execute(null),
                () => navigateSaveSelectionPageCommand.CanExecute(null) && condition()
            );

            return new CommonSaveOperationsViewModel(newCommand, selectedLocation, selectedSave);
        }

        [ObservableProperty]
        private bool menuIsOpen = false;

        public IRelayCommand NavigateSaveSelectionPageCommand => navigateSaveSelectionPageCommand;

        private void SelectedSave_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            ExportSaveCsvCommand.NotifyCanExecuteChanged();
            InspectSaveCommand.NotifyCanExecuteChanged();
        }

        [RelayCommand]
        private void OpenMenu()
        {
            MenuIsOpen = true;
        }

        [RelayCommand(CanExecute = nameof(CanExportSave))]
        private void ExportSave()
        {
            var sfd = new SaveFileDialog()
            {
                FileName = $"Palworld-{CachedSaveGame.IdentifierFor(selectedSave.Value)}.zip",
                Filter = "ZIP | *.zip",
                AddExtension = true,
                DefaultExt = "zip"
            };

            if (sfd.ShowDialog() == true)
            {
                using (var outStream = new FileStream(sfd.FileName, FileMode.Create))
                using (var archive = new ZipArchive(outStream, ZipArchiveMode.Create))
                {
                    var save = selectedSave.Value;

                    void Export(ISaveFile file, string basePath)
                    {
                        var filePaths = file.FilePaths.ToArray();
                        if (filePaths.Length == 1)
                        {
                            archive.CreateEntryFromFile(filePaths[0], $"{basePath}.sav");
                        }
                        else
                        {
                            for (int i = 0; i < filePaths.Length; i++)
                            {
                                archive.CreateEntryFromFile(filePaths[i], $"{basePath}-{i}.sav");
                            }
                        }
                    }

                    void ExportRaw(SaveFileLocation rawFile)
                    {
                        archive.CreateEntryFromFile(rawFile.ActualPath, $"_raw_/{rawFile.NormalizedPath}");
                    }

                    if (save.Level != null && save.Level.Exists)
                        Export(save.Level, "Level");

                    if (save.LevelMeta != null && save.LevelMeta.Exists)
                        Export(save.LevelMeta, "LevelMeta");

                    if (save.WorldOption != null && save.WorldOption.Exists)
                        Export(save.WorldOption, "WorldOption");

                    if (save.LocalData != null && save.LocalData.Exists)
                        Export(save.LocalData, "LocalData");

                    foreach (var player in save.Players.Where(p => p.Exists))
                    {
                        string playerId;
                        try
                        {
                            playerId = player.ReadPlayerContent().PlayerId;
                        }
                        catch
                        {
                            playerId = Path.GetFileNameWithoutExtension(player.FilePaths.First());
                        }
                        Export(player, $"Players/{playerId}");
                    }

                    foreach (var rawFile in save.RawFiles)
                        ExportRaw(rawFile);
                }
            }
        }
        private bool CanExportSave() => selectedSave != null;

        [RelayCommand(CanExecute = nameof(CanExportSaveCsv))]
        private void ExportSaveCsv()
        {
            var sfd = new SaveFileDialog()
            {
                FileName = $"Pals.csv",
                Filter = "CSV | *.csv",
                AddExtension = true,
                DefaultExt = "csv"
            };

            if (sfd.ShowDialog() == true)
            {
                var cachedSave = selectedSave.CachedValue;
                // CachedSaveGame reports the initial load failure. A cached null prevents
                // subsequent consumers from retrying the same failed load and showing it again.
                if (cachedSave == null) return;

                var csv = PalCSVExporter.Export(cachedSave, GameSettingsViewModel.Load(selectedSave.Value).ModelObject);

                try
                {
                    // (`Encoding.UTF8` adds a BOM, which Excel needs to show non-English names properly)
                    File.WriteAllText(sfd.FileName, csv, Encoding.UTF8);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    // most likely the previous export is still open in Excel, which locks the file
                    logger.Warning(e, "unable to write CSV file");
                    AdonisMessageBox.Show(App.Current.MainWindow, LocalizationCodes.LC_EXPORT_SAVE_CSV_FAILED.Bind().Value, caption: "");
                }
            }
        }
        private bool CanExportSaveCsv() => selectedSave?.Value?.IsValid == true;

        [RelayCommand(CanExecute = nameof(CanInspectSave))]
        private void InspectSave()
        {
            // Resolve the shared cached data before building the inspector. Load failures are
            // reported by CachedSaveGame and represented by a negatively cached null.
            var cachedSave = selectedSave.CachedValue;
            if (cachedSave == null) return;

            var loadingModal = new LoadingSaveFileModal();
            loadingModal.Owner = App.Current.MainWindow;
            loadingModal.DataContext = LocalizationCodes.LC_SAVE_INSPECTOR_LOADING.Bind();

            var vm = loadingModal.ShowDialogDuring(
                () => new SaveInspectorWindowViewModel(
                    selectedLocation,
                    selectedSave,
                    cachedSave,
                    GameSettingsViewModel.Load(selectedSave.Value).ModelObject
                )
            );

            var inspector = new SaveInspectorWindow() { DataContext = vm, Owner = App.Current.MainWindow };
            SaveInspectorWindowManager.Register(selectedSave.Value, inspector);
            inspector.Show();
        }
        private bool CanInspectSave() => selectedSave?.Value?.IsValid == true;
    }
}
