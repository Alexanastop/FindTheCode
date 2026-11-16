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
| 6 | Compose the image ([details](docs/step-6-composition.md)): `solution.png` | ✅ Done |
| 7 | Overall review and refinements ([findings](docs/step-7-review.md)) | ✅ Done |

## Run

```bash
dotnet run --project src/FindTheCode                          # tiles in ./tiles; writes ./output/arrangement.csv and ./output/solution.png
dotnet run --project src/FindTheCode -- my-tiles --output results/arrangement.csv --image results/105.png
dotnet run --project src/FindTheCode -- --compare-metrics      # also print the baseline edge metric
```

Runs are resumable: tiles already on disk are skipped, and a cached tile that turns out to be
corrupt is downloaded again automatically. Ctrl+C stops cleanly.
After downloading, the app loads every tile, extracts its edges and classifies it by its black
border (corner, edge or interior), and checks that the counts fit the 40 × 30 grid. It then builds
the edge cost table, solves the arrangement and saves `output/arrangement.csv` (or `--output`) and
the reassembled picture `output/solution.png` (or `--image`). Missing folders are created, and files
are written atomically. The picture shows the answer: **105**.
Exit codes: `0` success, `1` some tiles failed to download, `2` cancelled, `3` the tiles don't fit
the grid, `4` the puzzle couldn't be assembled, `5` invalid arguments, `6` an output file couldn't be
written (the message names the file, for example one open in an image viewer).

## Test

```bash
dotnet test --solution FindTheCode.slnx --filter-not-trait "Category=Integration"   # unit tests (CI, every push)
dotnet test --solution FindTheCode.slnx --filter-trait "Category=Integration"       # real blob + real-puzzle regression
dotnet test --solution FindTheCode.slnx --coverage --coverage-output-format cobertura  # with code coverage
```

## Design

```
src/FindTheCode/
  Program.cs                      composition root: arguments and wiring only
  PuzzleRun.cs                    steps 1-6 end to end, with self-repair of corrupt cached tiles
  ConsoleReport.cs                everything printed about a run
  CommandLineOptions.cs, ExitCode.cs, AppFailure.cs (expected exceptions -> message + exit code)
  Download/
    TileDownloader.cs             parallel download, skip cached, collect failures
    ConsoleDownloadProgress.cs    synchronous progress output
    Abstractions/                 ITileSource, ITileStore (owned by the downloader)
    Models/                       options (validated), progress, result
    Infrastructure/               HTTP blob source, file-system store, retry handler
  Puzzle/
    PuzzlePipeline.cs             steps 3-6 in order: load, match, solve, report, compose
    PuzzleOutput.cs               saves the arrangement and the picture
    TileAnalyzer.cs               pixels -> edges + black-border sides (pure, no I/O)
    TileLoader.cs                 load + analyse all tiles in parallel -> validated TileSet
    Abstractions/                 ITileImageSource
    Models/                       Rgb, TileImage, Edge, Side, TileRole, Tile, GridSize, TileSet
    Composing/                    ImageComposer (pure), ComposedImage
    Infrastructure/               PNG decoding and encoding (the only classes that know the
                                  imaging libraries), ArrangementCsv (the arrangement file format)
    Matching/                     IEdgeMetric (colour difference, gradient prediction),
                                  EdgeCompatibility (all-pairs cost table + best partners),
                                  PartnerRanking, MatchQuality
    Solving/                      PuzzleSolver (constrained Kruskal + fallback), ClusterForest
                                  (merge rules), PuzzleSolution (validated), SolutionReport
  Common/                         tile file naming; OutputFile (atomic writes, creates folders)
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
`latest-recommended` analyzers. Code style lives in `.editorconfig` and line endings in
`.gitattributes`; CI fails on formatting drift (`dotnet format --verify-no-changes`). Tests use xUnit
v3 on Microsoft.Testing.Platform (`global.json`). CI reports code coverage, and a separate
Integration workflow runs the real-puzzle regression test on PRs to `main`, weekly and on demand.
