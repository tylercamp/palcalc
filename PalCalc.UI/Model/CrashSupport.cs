using Microsoft.Win32;
using PalCalc.Solver.Rust;
using Serilog;
using System.Text.Json;
using PalCalc.SaveReader;
using PalCalc.SaveReader.SaveFile;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PalCalc.UI.Model
{
    internal static class CrashSupport
    {
        private const int MAX_HISTORY_LENGTH = 2;

        private static void Trim<T>(List<T> collection)
        {
            while (collection.Count > MAX_HISTORY_LENGTH) collection.RemoveAt(0);
        }

        private static List<ISaveGame> LoadedSaveHistory = new List<ISaveGame>();
        private static List<CachedSaveGame> ReferencedCachedSaveHistory = new List<CachedSaveGame>();

        public static void ReferencedSave(ISaveGame save)
        {
            if (save == null) return;

            if (LoadedSaveHistory.LastOrDefault() != save)
            {
                LoadedSaveHistory.Add(save);
                Trim(LoadedSaveHistory);
            }
        }

        public static void ReferencedCachedSave(CachedSaveGame cached)
        {
            if (cached == null) return;

            if (ReferencedCachedSaveHistory.LastOrDefault() != cached)
            {
                ReferencedCachedSaveHistory.Add(cached);
                Trim(ReferencedCachedSaveHistory);
            }
        }

        public static void RemoveReferences(ISaveGame save)
        {
            LoadedSaveHistory.Remove(save);
            ReferencedCachedSaveHistory.RemoveAll(csg => csg.UnderlyingSave == save);
        }

        private const int KB = 1000;
        private const int MB = KB * 1000;

        private static bool IsSmallDirectory(string targetPath)
        {
            long totalSize = 0;
            int count = 0;

            foreach (var path in Directory.EnumerateFiles(targetPath, "*", SearchOption.AllDirectories))
            {
                try
                {
                    totalSize += new FileInfo(path).Length;
                    count++;
                } catch { }

                if (count > 1000 || totalSize > 30 * MB) return false;
            }

            return true;
        }

        // The normal support export still includes settings, recent saves and
        // logs. For a caught native panic, include an explicit bounded JSON
        // diagnostic too, independent of logger level or buffered file writes.
        internal static void AddNativeDiagnostic(ZipArchive archive, RustSolverException failure)
        {
            if (failure?.Diagnostic == null) return;
            using var stream = archive.CreateEntry("native-diagnostic.json").Open();
            JsonSerializer.Serialize(stream, new
            {
                error = failure.Message,
                diagnostic = failure.Diagnostic,
                runContext = failure.RunContext,
            }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true });
        }

        internal static void OfferNativeDiagnostic(RustSolverException failure)
        {
            var answer = System.Windows.MessageBox.Show(
                failure.Message + "\n\nPathwork hit an internal error. PalCalc stopped the search. "
                + "Would you like to export CRASHLOG.zip for support? As usual, the ZIP can contain recent "
                + "game saves, settings and logs. Review it before sharing. Nothing is uploaded automatically.",
                "Pathwork", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Error);
            if (answer != System.Windows.MessageBoxResult.Yes) return;

            var dialog = new SaveFileDialog { FileName = "CRASHLOG.zip", Filter = "ZIP | *.zip", AddExtension = true, DefaultExt = "zip" };
            if (dialog.ShowDialog() != true) return;
            try
            {
                PrepareSupportFile(dialog.FileName, nativeFailure: failure);
            }
            catch (Exception ex)
            {
                Log.ForContext(typeof(CrashSupport)).Warning(ex, "Unable to export Pathwork support ZIP");
                System.Windows.MessageBox.Show("The support ZIP could not be created.", "Pathwork",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        public static string PrepareSupportFile(string outputPath = null, ISaveGame specificSave = null, RustSolverException nativeFailure = null)
        {
            outputPath ??= Path.GetFullPath("CRASHLOG.zip");
            if (File.Exists(outputPath)) File.Delete(outputPath);

            using (var outStream = new FileStream(outputPath, FileMode.Create))
            using (var archive = new ZipArchive(outStream, ZipArchiveMode.Create))
            {
                AddNativeDiagnostic(archive, nativeFailure);
                try
                {
                    var basePath = Path.GetFullPath(Storage.DataPath);
                    foreach (var f in Directory.EnumerateFiles(Storage.DataPath, "*", SearchOption.AllDirectories).Select(Path.GetFullPath))
                    {
                        try
                        {
                            archive.CreateEntryFromFile(f, f.Replace(basePath, "").TrimStart('/', '\\'));
                        }
                        catch { }
                    }
                }
                catch { }

                var saves = specificSave != null ? [specificSave] : LoadedSaveHistory;

                for (int i = 0; i < saves.Count; i++)
                {
                    try
                    {
                        var save = saves[i];
                        if (save == null) continue;

                        if (IsSmallDirectory(save.BasePath))
                        {
                            // try to get the whole save folder (if it's a reasonable size)
                            foreach (var f in Directory.EnumerateFiles(save.BasePath, "*", SearchOption.AllDirectories))
                            {
                                var relpath = f.Substring(save.BasePath.Length + 1).NormalizedPath();
                                if (relpath.Contains("backup/")) continue;

                                try
                                {
                                    archive.CreateEntryFromFile(f, $"save-{i}/{relpath}");
                                }
                                catch { }
                            }
                        }
                        else
                        {
                            void AddSaveFile(ISaveFile file, string nameBase)
                            {
                                try
                                {
                                    if (file.Exists)
                                    {
                                        var filePaths = file.FilePaths.ToArray();
                                        if (filePaths.Length == 1)
                                        {
                                            archive.CreateEntryFromFile(filePaths[0], $"save-{i}/{nameBase}.sav");
                                        }
                                        else
                                        {
                                            for (int fi = 0; fi <  filePaths.Length; fi++)
                                            {
                                                if (File.Exists(filePaths[fi]))
                                                    archive.CreateEntryFromFile(filePaths[fi], $"save-{i}/{nameBase}-{fi}.sav");
                                            }
                                        }
                                    }
                                }
                                catch { }
                            }

                            void AddRawSaveFile(SaveFileLocation rawFile)
                            {
                                try
                                {
                                    if (Path.Exists(rawFile.ActualPath))
                                    {
                                        archive.CreateEntryFromFile(rawFile.ActualPath, $"save-{i}-raw/{rawFile.NormalizedPath}");
                                    }
                                }
                                catch { }
                            }

                            AddSaveFile(save.Level, "Level");
                            AddSaveFile(save.LevelMeta, "LevelMeta");
                            AddSaveFile(save.LocalData, "LocalData");
                            AddSaveFile(save.WorldOption, "WorldOption");

                            foreach (var p in save.Players.Where(p => p.Exists))
                                AddSaveFile(p, $"Players/{Path.GetFileName(p.FilePaths.First())}");

                            // TODO - also need to store GlobalPalbox and DimensionalPalStorage

                            foreach (var r in save.RawFiles)
                                AddRawSaveFile(r);
                        }
                    }
                    catch { }
                }

                for (int i = 0; i < ReferencedCachedSaveHistory.Count; i++)
                {
                    try
                    {
                        var cached = ReferencedCachedSaveHistory[i];
                        if (cached?.UnderlyingSave == null) continue;

                        var filePath = Storage.SaveCachePathFor(cached.UnderlyingSave);
                        if (File.Exists(filePath)) archive.CreateEntryFromFile(filePath, $"save-cache-{i}.json");
                    }
                    catch { }
                }

                foreach (var path in Directory.EnumerateFiles(App.LogFolder).OrderByDescending(File.GetLastWriteTime).Take(MAX_HISTORY_LENGTH))
                {
                    try
                    {
                        // (the current log is still open for writing, which `CreateEntryFromFile` doesn't allow for, so we
                        // need to open it ourselves with `FileShare.ReadWrite`)
                        using var logStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

                        var entry = archive.CreateEntry("logs/" + Path.GetFileName(path));
                        entry.LastWriteTime = File.GetLastWriteTime(path);

                        using var entryStream = entry.Open();
                        logStream.CopyTo(entryStream);
                    }
                    catch { }
                }
            }

            return outputPath;
        }
    }
}
