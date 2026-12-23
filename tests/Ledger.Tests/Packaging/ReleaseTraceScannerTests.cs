using System.Text;
using AwesomeAssertions;
using Cadran.ReleaseTraces;

namespace Ledger.Tests.Packaging;

/// <summary>The check that a release holds no path of the machine that built it.</summary>
public sealed class ReleaseTraceScannerTests : IDisposable
{
    private const string BuildFolder = @"X:\Build\Someone\Cadran";

    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("cadran-traces-");

    [Fact]
    public async Task Find_WhenNoFileHoldsAPath_ReturnsNothing()
    {
        await WriteAsync("app/Ledger.dll", Encoding.UTF8.GetBytes("/_/Ledger/Program.cs"));

        var traces = await ReleaseTraceScanner.FindAsync(directory.FullName, [BuildFolder], CancellationToken.None);

        traces.Should().BeEmpty();
    }

    [Fact]
    public async Task Find_WhenABinaryHoldsThePathInUtf8_ReturnsTheFile()
    {
        await WriteAsync("app/Ledger.pdb", [0, 1, .. Encoding.UTF8.GetBytes(@"X:\Build\Someone\Cadran\Ledger\Program.cs"), 0]);

        var traces = await ReleaseTraceScanner.FindAsync(directory.FullName, [BuildFolder], CancellationToken.None);

        traces.Should().ContainSingle().Which.File.Should().Be("app/Ledger.pdb");
    }

    [Fact]
    public async Task Find_WhenABinaryHoldsThePathInUtf16WithOtherCaseAndSlashes_ReturnsTheFile()
    {
        await WriteAsync("Cadran.Launcher.exe", Encoding.Unicode.GetBytes("x:/build/someone/cadran/Cadran.Launcher/Program.cs"));

        var traces = await ReleaseTraceScanner.FindAsync(directory.FullName, [BuildFolder], CancellationToken.None);

        traces.Should().ContainSingle().Which.File.Should().Be("Cadran.Launcher.exe");
    }

    [Fact]
    public async Task Find_WhenADocumentHoldsAGivenWord_ReturnsTheFileAndThatWord()
    {
        await WriteAsync("README.md", Encoding.UTF8.GetBytes("The copy lives under Someone's folder."));

        var traces = await ReleaseTraceScanner.FindAsync(directory.FullName, [BuildFolder, "someone"], CancellationToken.None);

        traces.Should().ContainSingle().Which.Should().Be(new ReleaseTrace("README.md", "someone"));
    }

    [Fact]
    public async Task Find_WhenATermIsEmpty_IgnoresIt()
    {
        await WriteAsync("README.md", Encoding.UTF8.GetBytes("Any text."));

        var traces = await ReleaseTraceScanner.FindAsync(directory.FullName, [string.Empty], CancellationToken.None);

        traces.Should().BeEmpty();
    }

    public void Dispose() => directory.Delete(recursive: true);

    private Task WriteAsync(string relativePath, byte[] content)
    {
        var path = Path.Combine(directory.FullName, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? directory.FullName);
        return File.WriteAllBytesAsync(path, content);
    }
}
