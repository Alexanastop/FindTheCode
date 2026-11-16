namespace FindTheCode;

/// <summary>Process exit codes, so scripts and CI can tell failures apart.</summary>
internal enum ExitCode
{
    Success = 0,
    DownloadIncomplete = 1,
    Cancelled = 2,
    InvalidTiles = 3,
    Unsolvable = 4,
    InvalidArguments = 5,
    OutputFailed = 6,
}
