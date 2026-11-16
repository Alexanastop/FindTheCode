# Step 4: Edge matching

Placement (step 5) needs to know how well any tile fits to the right of, or below, any other.
This step defines that cost, precomputes it for every pair, and measures which cost function
works best on the real tiles.

## Metrics

Both implement `IEdgeMetric.Dissimilarity(first, second)`, called with the edges that would touch,
(A.Right, B.Left) or (A.Bottom, B.Top). 0 means a perfect seam.

| Metric | Formula, per pixel along the seam | Strength | Weakness |
|---|---|---|---|
| `ColourDifferenceMetric` | ‖A.outer − B.outer‖² | Simple baseline | Assumes neighbours share a colour: on a gradient it prefers a flat edge over the true continuation |
| `GradientPredictionMetric` | ‖(2·A.outer − A.inner) − B.outer‖² + ‖(2·B.outer − B.inner) − A.outer‖² | Each side *predicts* the pixel across the seam, so a smooth gradient costs ~0. Symmetric | Needs the inner line, which step 3 already extracts |

The unit test `OnAGradient_PredictionPicksTheContinuation_WhileColourDifferencePicksAFlatEdge`
shows the difference on a three-pixel example.

## Precomputation

`EdgeCompatibility.Build` evaluates the metric for all 1200 × 1200 ordered pairs in both directions
(about 2.9 M edge comparisons) in parallel, in about 0.5 s. Lookups are then O(1) by tile number.

A pair costs `Impossible` when it can never be adjacent: a tile next to itself, or a seam where
either facing side is the black image border. The table enforces this, so placement can't put a
border tile inside the image by accident. Dark photo edges (brightness 17–30) would otherwise score
well against the black border.

The normal run builds the table with gradient prediction only. `--compare-metrics` also runs the
colour-difference baseline and prints both, to re-check the decision below.

## Which metric? Measured on the real tiles

There's no ground truth yet, so `MatchQuality` uses two answer-free signals:

- **Best buddies:** pairs (A, B) where B is A's cheapest neighbour *and* A is B's. Mutual best
  matches are almost always right. That was an assumption from the literature until the puzzle was
  solved; checked against the answer, 2271 of 2272 are true neighbours (99.96%, see step 5). The
  ideal is the number of true seams (1170 horizontal, 1160 vertical).
- **Ratio** best ÷ second-best cost per tile: lower means a clearer winner.

| Metric | Horizontal best buddies | Vertical best buddies | Median ratio (h / v) | 90th pct ratio (h / v) |
|---|---|---|---|---|
| Colour difference | 1117 / 1170 (95.5%) | 1076 / 1160 (92.8%) | 0.118 / 0.118 | 0.561 / 0.639 |
| **Gradient prediction** | **1144 / 1170 (97.8%)** | **1128 / 1160 (97.2%)** | **0.083 / 0.082** | **0.362 / 0.398** |

**Decision: gradient prediction.** It is better on every measure. The hard cases improve most: the
90th-percentile ratio drops from about 0.6 to about 0.38, which is exactly the problem step 2 found.

## What this means for step 5

- About 2.5% of seams are still not mutual best matches, so placement shouldn't trust any single
  edge blindly. It should use both known neighbours (left and above), fill the border ring first
  (border tiles have far fewer candidates), and treat best buddies as the most reliable anchors.
- The four known corners act as checkpoints: the top row must end at tile 99, and the left column
  must end at tile 693.
