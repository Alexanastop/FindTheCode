# FindTheCode

A .NET 10 console app that solves an image-tile puzzle: 1200 PNG tiles, sliced from a 40 × 30 grid and
named in random order, have to be put back together to reveal a number. The original image has a
black border, which identifies the edge and corner tiles.

## Status

| Step | What | Status |
|---|---|---|
| 1 | Download the 1200 tiles | ✅ Done |
| 2 | Explore the data ([findings](docs/step-2-data-exploration.md)) | ✅ Done |
| 3 | Load tiles, extract edges, classify border tiles | ✅ Done |
| 4 | Edge similarity ([comparison](docs/step-4-edge-matching.md)) | ✅ Done |
| 5 | Placement ([approaches and results](docs/step-5-placement.md)): the number is **105** | ✅ Done |
| 6–7 | Compose the image, refine | ⏳ Next |

## Run

```bash
dotnet run --project src/FindTheCode                          # tiles in ./tiles, writes ./arrangement.csv
dotnet run --project src/FindTheCode -- D:\tiles --output D:\out\arrangement.csv
dotnet run --project src/FindTheCode -- --compare-metrics      # also print the baseline edge metric
```

Runs are resumable: tiles already on disk are skipped. Ctrl+C stops cleanly.
After downloading, the app loads every tile, extracts its edges and classifies it by its black
border (corner, edge or interior), and checks that the counts fit the 40 × 30 grid. It then builds
the edge cost table, solves the arrangement and writes it to `arrangement.csv` (or `--output`).
Exit codes: `0` success, `1` some tiles failed to download, `2` cancelled, `3` the tiles don't fit
the grid, `4` the puzzle couldn't be assembled, `5` invalid arguments.

## Test

```bash
dotnet test FindTheCode.slnx --filter "Category!=Integration"   # unit tests (run in CI)
dotnet test FindTheCode.slnx --filter "Category=Integration"    # real blob + real-puzzle regression test
```

## Design

```
src/FindTheCode/
  Program.cs                      composition root: wiring, arguments, console output
  CommandLineOptions.cs, ExitCode.cs
  Download/
    TileDownloader.cs             parallel download, skip cached, collect failures
    ConsoleDownloadProgress.cs    synchronous progress output
    Abstractions/                 ITileSource, ITileStore (owned by the downloader)
    Models/                       options (validated), progress, result
    Infrastructure/               HTTP blob source, file-system store, retry handler
  Puzzle/
    PuzzlePipeline.cs             steps 3-5 in order: load, match, solve, report
    TileAnalyzer.cs               pixels -> edges + black-border sides (pure, no I/O)
    TileLoader.cs                 load + analyse all tiles in parallel -> validated TileSet
    Abstractions/                 ITileImageSource
    Models/                       Rgb, TileImage, Edge, Side, TileRole, Tile, GridSize, TileSet
    Infrastructure/               PNG decoding (the only class that knows the imaging library),
                                  ArrangementCsv (the arrangement file format)
    Matching/                     IEdgeMetric (colour difference, gradient prediction),
                                  EdgeCompatibility (all-pairs cost table + best partners),
                                  PartnerRanking, MatchQuality
    Solving/                      PuzzleSolver (constrained Kruskal + fallback), ClusterForest
                                  (merge rules), PuzzleSolution (validated), SolutionReport
  Common/                         tile file naming shared by download and puzzle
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
- **A validated tile set.** `TileSet.Create` rejects tiles that don't fit the grid (wrong count,
  duplicates, mixed tile sizes, impossible borders, wrong number of corners or edges), so later steps
  can rely on it. A missing or corrupt tile file is reported with its number and path.
  The black threshold is strict (≤ 10) because the photo has very dark edges; see
  [step 2](docs/step-2-data-exploration.md).
- **The imaging library is behind one class.** PNG decoding uses StbImageSharp (public domain, fully
  managed). ImageSharp was rejected: 3.2+/4.x need a licence key for Release builds, and 3.1.x has
  known vulnerabilities that fail the build under NuGet audit.
- **Edge metrics are a strategy (`IEdgeMetric`), chosen by measurement.** Two real alternatives exist,
  and they were compared on the real tiles without ground truth (best buddies, best ÷ second-best
  ratio). Gradient prediction won: 97.5% best buddies against 94%. See
  [step 4](docs/step-4-edge-matching.md).
- **Placement joins the most confident seams first, anywhere.** A greedy that grows from the corners
  reached only 42–59% mutual best seams, because the image border is grass and its mistakes can't be
  undone. Constrained Kruskal reaches 97.5% and the correct image. See
  [step 5](docs/step-5-placement.md).
- **No DDD.** There's no business domain here (no invariants, lifecycle or bounded contexts), so
  aggregates and repositories would be over-engineering. The puzzle core will use value objects
  (`record`) and names from the problem instead.

Build settings live in `Directory.Build.props`: nullable enabled, warnings as errors and
`latest-recommended` analyzers. Code style lives in `.editorconfig`.
