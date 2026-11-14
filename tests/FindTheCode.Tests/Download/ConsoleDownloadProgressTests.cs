using FindTheCode.Download;
using FindTheCode.Download.Models;

namespace FindTheCode.Tests.Download;

public class ConsoleDownloadProgressTests
{
    [Fact]
    public void Report_PrintsEveryNthAndTheLastOne()
    {
        using var output = new StringWriter();
        var sut = new ConsoleDownloadProgress(output, every: 5);

        for (var i = 1; i <= 12; i++)
            sut.Report(new DownloadProgress(i, 12));

        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(["  5/12", "  10/12", "  12/12"], lines);
    }
}
