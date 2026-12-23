using Cadran.ReleaseTraces;

// Called by scripts/package-release.ps1 before an archive is written. Exit code 1 lists the files that hold a term.
//   Cadran.ReleaseTraces <staging folder> <path or word>...
const string Usage = "Usage: Cadran.ReleaseTraces <staging folder> <path or word>...";

if (args is not [var staging, .. var terms] || terms.Length == 0)
{
    await Console.Error.WriteLineAsync(Usage).ConfigureAwait(false);
    return 2;
}

var traces = await ReleaseTraceScanner.FindAsync(staging, terms, CancellationToken.None).ConfigureAwait(false);
foreach (var trace in traces)
{
    await Console.Error.WriteLineAsync($"{trace.File} holds {trace.Term}").ConfigureAwait(false);
}

return traces.Count == 0 ? 0 : 1;
