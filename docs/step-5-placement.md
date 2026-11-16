# Step 5: Placement

Using the step 4 cost table, every tile has to be assigned a position in the 40 × 30 grid.
Three approaches were tried, and each was checked by rendering the arrangement and with
`SolutionReport`: the share of placed seams that are mutual best matches (the data allows about
97.5%, see step 4) and the total seam cost.

## Results

| # | Approach | Mutual best seams | Total cost | Result |
|---|---|---|---|---|
| 1 | Greedy, growing from all 4 corners at once, most confident position first | 41.8% | — | Four regions grew independently and disagreed where they met |
| 2 | Same greedy, one region from one corner (each corner tried, lowest cost kept) | 59.3% (best corner) | 475.7 M (others 626.7 M, 842.0 M, 863.3 M) | Left half correct, right half scrambled after one wrong top-border tile |
| 3 | **Constrained Kruskal: join the most confident seams first, anywhere** | **97.5%** | **47.9 M** | **Correct image: the number is 105** |

### Why the greedy failed

The image is a mosaic on grass, and the outer one or two tiles of every side are **grass**, a
repetitive texture where seams are least certain. Growing from a corner means deciding those
uncertain seams first, and a greedy can't undo a decision: one wrong border tile shifts everything
placed after it.

### What works: constrained Kruskal (`PuzzleSolver`)

After Gallagher (2012):

1. **Candidate seams.** For every tile and side, take the 30 cheapest partners from the cost table.
2. **Confidence** of a seam A→B is how much better it is than both tiles' best alternatives:
   `max(cost(A,B) ÷ cost(A, best other), cost(A,B) ÷ cost(best other, B))`, lower is more
   confident. It is scale-free, so seams in busy and in flat areas compare fairly.
3. **Merge clusters in confidence order.** Every tile starts as its own cluster. A seam between two
   clusters shifts one so the two tiles touch, unless that would:
   - put two tiles on one position;
   - make the cluster larger than 40 × 30;
   - put a black border side anywhere but on the cluster's matching outer edge (for example a
     left-border tile with something to its left);
   - give a cluster with both left and right borders a width other than exactly 40 (the same for
     top/bottom and 30).
4. When one cluster holds all tiles, it is the arrangement. The border rules guarantee that it
   fills the grid exactly with every tile in a position of its role, which `PuzzleSolution`
   verifies.

Confident mosaic seams are joined first and the grass is decided last, constrained by everything
around it. It runs in under a second. `ClusterForest` keeps each cluster's bounds and border lines,
so checking a merge costs O(tiles moved), not O(cluster size).

**If the candidates aren't enough.** The first attempt uses 30 candidates per tile and side. If the
clusters can't be connected, the solver retries with every possible seam. If that fails too, it
throws `PuzzleUnsolvableException`, saying how many clusters each attempt left, and the app exits
with code 4 instead of crashing.

### Why 30 candidates (measured on the solved puzzle)

`SolutionReport` records, for every placed seam, where the true neighbour ranks among each tile's
candidates on that side:

| Rank of the true neighbour | Share of seams |
|---|---|
| 1st (cheapest) | 97.5% |
| Top 3 | 98.3% |
| Top 30 | 99.5% |
| Worst | 280th |

The worst cases are in flat areas. Not every seam has to be a candidate, though: the clusters only
need enough confident seams to connect every tile, and the rest follows from the geometry. 30
connects everything on the first attempt, and the fallback covers puzzles where it wouldn't.

## Verification

- **Real tiles:** the rendered arrangement is the complete, undistorted picture: two orange tulips
  and the number **105** in blue tiles, inside a blue frame on grass. 2271 of 2330 seams are mutual
  best matches, the same as the step 4 ceiling.
- **Unit tests:** synthetic pictures (linear and non-linear "waves") are cut into tiles, the numbers
  are **shuffled** as in the real puzzle, and the solver must recover the exact arrangement for
  several shuffles and sizes. `ClusterForest` has its own tests for every merge rule.
- **Regression test on the real tiles** (`Category=Integration`, not run in CI): solving must
  reproduce `tests/FindTheCode.Tests/Integration/expected-arrangement.csv` exactly. That file is the
  arrangement verified by eye.
- **Best buddies checked against the answer:** of 2272 mutual best matches, 2271 are true
  neighbours (99.96%). This confirms the assumption from step 4.

## Output

The app writes the arrangement (`ArrangementCsv`) to `arrangement.csv` in the current directory, or
to the file given with `--output`: 30 lines of 40 tile numbers, row by row. Step 6 composes the
final image from it.
