using System.Text.Json;
using PalCalc.Solver.Rust;

namespace PalCalc.Solver.Tests;

[TestClass]
public sealed class RustDiagnosticTests
{
    [TestMethod]
    public void LegacyErrorRemainsOrdinarySolverFailure()
    {
        var reply = RustSolverLibrary.ParseReply("""{"ok":false,"error":"invalid request"}""");
        Assert.IsFalse(reply.IsSuccess);
        Assert.AreEqual("invalid request", reply.Error);
        Assert.IsNull(reply.Diagnostic);
        Assert.IsFalse(reply.ToException().IsInternalError);
    }

    [TestMethod]
    public void PanicPayloadPreservedWithoutReplacingUserMessage()
    {
        var reply = RustSolverLibrary.ParseReply("""
            {"ok":false,"error":"internal error","diagnostic":{"kind":"panic","message":"worker panicked",
            "operation":"pcs_solve","location":"search.rs:42:1","backtrace":"frame1\nframe2","thread":"worker-1"}}
            """);
        var error = reply.ToException();
        Assert.IsTrue(error.IsInternalError);
        Assert.AreEqual("internal error", error.Message);
        Assert.AreEqual("worker panicked", error.Diagnostic!.Message);
        Assert.AreEqual("pcs_solve", error.Diagnostic.Operation);
        Assert.AreEqual("search.rs:42:1", error.Diagnostic.Location);
        Assert.AreEqual("frame1\nframe2", error.Diagnostic.Backtrace);
        Assert.AreEqual("worker-1", error.Diagnostic.Thread);
    }

    [TestMethod]
    public void UnknownOrMalformedDiagnosticDoesNotBreakLegacyErrorHandling()
    {
        foreach (var value in new[] { "null", "[]", "42", """{"kind":"future"}""", """{"message":"no kind"}""" })
        {
            var reply = RustSolverLibrary.ParseReply($$"""{"ok":false,"error":"bad request","diagnostic":{{value}}}""");
            Assert.AreEqual("bad request", reply.Error);
            Assert.IsNull(reply.Diagnostic);
        }
        var partialPanic = RustSolverLibrary.ParseReply("""{"ok":false,"error":"failed","diagnostic":{"kind":"panic","message":7,"location":false}}""");
        Assert.IsTrue(partialPanic.ToException().IsInternalError);
        Assert.IsNull(partialPanic.Diagnostic!.Location);
        Assert.AreEqual("unknown", partialPanic.Diagnostic.Operation);
        Assert.IsFalse(RustSolverLibrary.ParseReply("[]").IsSuccess);
        Assert.IsFalse(RustSolverLibrary.ParseReply("invalid JSON").IsSuccess);
        Assert.IsTrue(RustSolverLibrary.ParseReply("""{"ok":true,"value":{"handle":1}}""").IsSuccess);
    }

    [TestMethod]
    public void LargeDiagnosticIsBoundedBeforeLoggingOrExport()
    {
        var json = JsonSerializer.Serialize(new
        {
            ok = false,
            error = "panic",
            diagnostic = new { kind = "panic", message = new string('m', 9000), operation = "solve", backtrace = new string('b', 50000) },
        });
        var diag = RustSolverLibrary.ParseReply(json).Diagnostic!;
        Assert.IsTrue(diag.Message.Length < 4200);
        Assert.IsTrue(diag.Backtrace!.Length < 33000);
        StringAssert.EndsWith(diag.Backtrace, "[truncated]");
    }
}
