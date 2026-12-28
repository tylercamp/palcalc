using System.IO;
using System.IO.Compression;
using System.Text.Json;
using PalCalc.Solver.Rust;
using PalCalc.UI.Model;

namespace PalCalc.UI.Tests;

[TestClass]
[DoNotParallelize]
public sealed class NativeCrashSupportTests
{
    [TestMethod]
    public void ExistingSupportZipCanIncludeNativeDiagnosticWithoutOrdinaryErrorEntries()
    {
        using var bytes = new MemoryStream();
        using (var archive = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            archive.CreateEntry("logs/log.txt");
            CrashSupport.AddNativeDiagnostic(archive, new RustSolverException("ordinary"));
            CrashSupport.AddNativeDiagnostic(archive, new RustSolverException("internal",
                new RustDiagnostic("panic", "native panic", "pcs_solve", "search.rs:42", "frame", "worker")));
        }
        bytes.Position = 0;
        using var read = new ZipArchive(bytes, ZipArchiveMode.Read);
        Assert.HasCount(2, read.Entries);
        Assert.IsNotNull(read.GetEntry("logs/log.txt"));
        using var json = JsonDocument.Parse(read.GetEntry("native-diagnostic.json")!.Open());
        var root = json.RootElement;
        Assert.AreEqual("internal", root.GetProperty("error").GetString());
        Assert.AreEqual("native panic", root.GetProperty("diagnostic").GetProperty("message").GetString());
        Assert.AreEqual("frame", root.GetProperty("diagnostic").GetProperty("backtrace").GetString());
        Assert.AreEqual("worker", root.GetProperty("diagnostic").GetProperty("thread").GetString());
    }
    [TestMethod]
    public void SyntheticSupportFileContainsExistingLogAndNativePanic()
    {
        // Isolate all paths from any real settings, logs or saves on this computer.
        var workspace = Directory.CreateTempSubdirectory("palcalc-native-crash-test-");
        var oldDirectory = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = workspace.FullName;
            Directory.CreateDirectory("data");
            Directory.CreateDirectory("log");
            File.WriteAllText(Path.Combine("data", "settings.json"), "{}");
            // Keep the active log open for writing throughout export, as Serilog does.
            using var writer = new FileStream(Path.Combine("log", "log.txt"),
                FileMode.Create, FileAccess.Write, FileShare.Read);
            writer.Write(System.Text.Encoding.UTF8.GetBytes("synthetic Pathwork log"));
            writer.Flush();
            var output = Path.Combine(workspace.FullName, "CRASHLOG.zip");
            var failure = new RustSolverException("internal", new RustDiagnostic("panic", "test panic", "pcs_solve"));
            Assert.AreEqual(output, CrashSupport.PrepareSupportFile(output, nativeFailure: failure));
            using var archive = ZipFile.OpenRead(output);
            Assert.IsNotNull(archive.GetEntry("settings.json"));
            var logEntry = archive.GetEntry("logs/log.txt");
            Assert.IsNotNull(logEntry, "The active log must be included in the support ZIP.");
            using var log = new StreamReader(logEntry.Open());
            Assert.AreEqual("synthetic Pathwork log", log.ReadToEnd());
            using var json = JsonDocument.Parse(archive.GetEntry("native-diagnostic.json")!.Open());
            Assert.AreEqual("test panic", json.RootElement.GetProperty("diagnostic").GetProperty("message").GetString());
        }
        finally
        {
            Environment.CurrentDirectory = oldDirectory;
            workspace.Delete(recursive: true);
        }
    }
}
