# Step 2: Data exploration

Before writing the solver, the 1200 downloaded tiles were analysed with a throwaway script to answer
the questions the algorithm depends on. These are the findings and what they mean for the design.

## Findings

| Question | Answer |
|---|---|
| Tile size | All 1200 tiles are **40 × 40 px**, so the solved image is **1600 × 1200 px** |
| Pixel format | 32 bpp RGBA, but **fully opaque** (min alpha = 255). Alpha can be ignored |
| What "black" means | The border is **pure black, RGB (0, 0, 0)**. The picture itself has very dark pixels (brightness 17–30) on many tile edges |
| Border thickness | Exactly **1 px**: the outermost row or column of an edge tile |
| Edge-tile counts (strict black) | top 40, bottom 40, left 30, right 30, corners 4, interior 1064, matching the 40 × 30 grid exactly |
| Corners | top-left **466**, top-right **99**, bottom-left **693**, bottom-right **591** |
| Rotation | None. The counts split as 40/40 (top/bottom) and 30/30 (left/right), and each corner has two *adjacent* black sides in the expected orientation |
| Overlap between tiles | None. No interior edge has a zero-distance partner, so adjacent tiles share a seam, not duplicated pixels |
| Image content | Photo-like: ~659,000 distinct colours and no near-uniform tiles, so edges carry a lot of signal |
| How clear is the best match (right neighbour, 200 interior tiles) | Ratio of best to second-best SSD distance: median **0.12** (a clear winner), but the 90th percentile is **0.62** and the worst is about **1.0** |

## Consequences for the design

1. **Black detection must be strict.** A threshold of `≤ 10` (or exactly 0) gives the exact expected
   counts. A threshold of 30 already misclassifies about 25 tiles as corners, because the photo has
   dark edges. Use `max(R, G, B) == 0` along the whole outer line, which also tolerates no noise. Here
   that's correct.
2. **The border is a hard constraint, not a hint.** Every tile's position class (corner, top, bottom,
   left, right, interior) is known before placement, which cuts the candidates per position from
   1200 to at most 1064, and to exactly 1 for corners.
3. **Start from a known anchor.** Tile 466 is the top-left corner. The other three corners are also
   known, which gives fixed checkpoints: the top row must end at tile 99, and the left column must
   end at tile 693.
4. **A single-edge greedy won't be enough everywhere.** About 10% of edges have a weak winner
   (ratio > 0.6). The placement should use **both** known neighbours (left and top), place the border
   ring first, and preferably use a prediction-based metric (gradient continuation across the seam)
   instead of plain SSD on the last column.
5. **No rotation or overlap handling is needed**, which keeps the model simple: a tile is placed by
   position only.

## How it was measured

A file-based C# script (`dotnet run explore.cs -- <tilesDir>`, ImageSharp) loaded every tile and:

- recorded size, bits per pixel and the alpha range;
- for each side, took the brightest pixel on the outer line, and counted sides whose brightest pixel
  is at or below thresholds 0, 10, 30 and 60;
- counted consecutive black lines from the edge to get the border thickness;
- for 200 interior tiles, computed the SSD between the right column and every candidate's left
  column, and compared the best distance with the second best.

The script is exploratory and isn't part of the solution. The solver will re-implement what it
needs, with tests.
