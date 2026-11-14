using FindTheCode.Download.Models;

namespace FindTheCode.Download;

/// <summary>
/// Prints progress synchronously on the reporting thread. <see cref="Progress{T}"/> would post to
/// the thread pool in a console app, so lines could appear out of order or after the summary.
/// </summary>
internal sealed class ConsoleDownloadProgress(TextWriter output, int every = 100) : IProgress<DownloadProgress>
{
    public void Report(DownloadProgress value)
    {
        if (value.Completed % every == 0 || value.Completed == value.Total)
            output.WriteLine($"  {value.Completed}/{value.Total}");
    }
}
