# Step 7: Overall review and refinements

With the puzzle solved and pinned by a regression test, step 7 reviewed the whole project
(about 2,200 lines of code and 2,600 lines of tests) instead of the algorithm.

## What was *not* changed, and why

- **The algorithm.** The arrangement is verified: the 59 seams that aren't mutual best matches are
  all correct, because the regression test matches the image checked by eye. A refinement pass (for
  example local swaps) would add complexity for no gain.
- **Performance.** A full run takes about 2.5 s, of which about 0.9 s is the cost table and 0.7 s
  is solving. Nothing to optimise.

## Findings and fixes

| Finding | Fix |
|---|---|
| Style rules existed but weren't enforced: `dotnet format --verify-no-changes` reported **4,743** violations (line endings, BOMs, a naming rule that also caught `static readonly` fields) | `.gitattributes` (`eol=crlf`) aligned with `.editorconfig`; naming rule fixed (PascalCase for `const` and `static readonly`); `dotnet format` run once; CI now fails on any formatting drift. Line endings are normalised by Git, so only files with real changes show up in the diff |
| CI never ran the real-puzzle regression test | New **Integration** workflow: on PRs to `main`, weekly, and on demand, with the tiles cached between runs |
| CI result for the last two commits unknown | Checked: both green |
| `RetryHandler(maxAttempts: 0)` retried a 503 forever; `ConsoleDownloadProgress(every: 0)` divided by zero | Constructor validation, with tests |
| `PngTileImageSource` reported *any* exception (including our own bugs) as a corrupt tile | Only disk errors and the third-party decoder's errors become `CorruptTileException`; everything else surfaces as a bug |
| `TileSet.Create(grid, null)` threw `NullReferenceException` | `ArgumentNullException` |
| `MatchQualityAnalyzer` re-ranked partners that `EdgeCompatibility` had already ranked | Uses the precomputed rankings; the step-4 numbers are unchanged |
| A corrupt cached tile stopped the run with "delete it and run again" | **Self-repair:** `PuzzleRun` removes the tile, downloads it again and retries, once per tile. Checked on the real tiles: tile 733 corrupted on purpose came back byte-for-byte identical, and the run succeeded |
| Console output lived in `Program` and wasn't tested | `ConsoleReport(TextWriter)`, with tests; `Program` is now only arguments and wiring |
| Test stack on older major versions; Windows-only tests "passed" on Linux | xUnit v3 on Microsoft.Testing.Platform (required for xUnit v3 4.x on the .NET 10 SDK, opted in by `global.json`); Windows-only tests are now real skips (`Assert.SkipUnless`) |
| Coverage collector installed but unused | CI collects coverage (Cobertura) and shows the line rate in the job summary: **93.4% lines, 94.9% branches**. The only gaps are `Program` (composition root) and one exception constructor |
| GitHub Actions on older major versions | `checkout@v7`, `setup-dotnet@v6`, `upload-artifact@v7`, `cache@v6` |

## Test command changes

With Microsoft.Testing.Platform, the `dotnet test` options changed:

```bash
dotnet test --solution FindTheCode.slnx --filter-not-trait "Category=Integration"
dotnet test --solution FindTheCode.slnx --filter-trait "Category=Integration"
dotnet test --solution FindTheCode.slnx --coverage --coverage-output-format cobertura
```
