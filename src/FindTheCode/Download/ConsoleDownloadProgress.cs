using FindTheCode.Download.Models;

namespace FindTheCode.Download;

/// <summary>
/// Prints progress synchronously on the reporting thread. <see cref="Progress{T}"/> would post to
/// the thread pool in a console app, so lines could appear out of order or after the summary.
/// </summary>
internal sealed class ConsoleDownloadProgress : IProgress<DownloadProgress>
{
    private readonly TextWriter _output;
    private readonly int _every;

    public ConsoleDownloadProgress(TextWriter output, int every = 100)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentOutOfRangeException.ThrowIfLessThan(every, 1);   // 0 would divide by zero on the first report
        _output = output;
        _every = every;
    }

    public void Report(DownloadProgress value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Completed % _every == 0 || value.Completed == value.Total)
            _output.WriteLine($"  {value.Completed}/{value.Total}");
    }
}
