# FindTheCode

A .NET 10 console app that solves an image-tile puzzle: 1200 PNG tiles, sliced from a 40 × 30 grid and
named in random order, have to be put back together to reveal a number. The original image has a
black border, which identifies the edge and corner tiles.

## Status

| Step | What | Status |
|---|---|---|
| 1 | Download the 1200 tiles | ✅ Done |
| 2 | Explore the data ([findings](docs/step-2-data-exploration.md)) | ✅ Done |
| 3 | Load tiles, extract edges, classify border tiles | ⏳ Next |
| 4–5 | Edge similarity and placement | ⏳ |
| 6–7 | Compose the image, refine | ⏳ |

## Run

```bash
dotnet run --project src/FindTheCode            # downloads to ./tiles
dotnet run --project src/FindTheCode -- D:\tiles # custom folder
```

Runs are resumable: tiles already on disk are skipped. Ctrl+C stops cleanly.
Exit codes: `0` all tiles downloaded, `1` some tiles failed, `2` cancelled.

## Test

```bash
dotnet test FindTheCode.slnx --filter "Category!=Integration"   # unit tests (run in CI)
dotnet test FindTheCode.slnx --filter "Category=Integration"    # hits the real blob container
```

## Design

```
src/FindTheCode/
  Program.cs                      composition root
  Download/
    TileDownloader.cs             parallel download, skip cached, collect failures
    ConsoleDownloadProgress.cs    synchronous progress output
    Abstractions/                 ITileSource, ITileStore (owned by the downloader)
    Models/                       options (validated), progress, result
    Infrastructure/               HTTP blob source, file-system store, retry handler
tests/FindTheCode.Tests/          mirrors src/
```

Key decisions:

- **Dependency inversion at the I/O seams.** `TileDownloader` depends on `ITileSource` and
  `ITileStore`, so it's unit-tested without network or disk.
- **Retries as an `HttpClient` handler.** Exponential backoff with jitter, `Retry-After` support and
  a per-attempt timeout. Only transient failures are retried (network errors, timeouts, 408, 429, 5xx).
- **Failures don't stop the run.** A tile that fails, including on timeout, is recorded and the
  next run fetches only what's missing. Only a real cancellation stops the run.
- **Atomic writes.** Each tile is written to a unique temp file and renamed, so an interrupted run
  never leaves a half-written file that looks cached.
- **Validation at the edge.** The PNG signature is checked, so an HTML error page is never cached as a
  tile, and invalid options fail fast.
- **No DDD.** There's no business domain here (no invariants, lifecycle or bounded contexts), so
  aggregates and repositories would be over-engineering. The puzzle core will use value objects
  (`record`) and names from the problem instead.

Build settings live in `Directory.Build.props`: nullable enabled, warnings as errors and
`latest-recommended` analyzers. Code style lives in `.editorconfig`.
