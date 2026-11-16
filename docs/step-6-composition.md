# Step 6: Composing the image

The solution from step 5 is turned into the picture itself, so the answer can be read from a file
the app produces, not from a throwaway render.

## How

- **`ImageComposer.Compose(solution)`** is pure: it copies every tile's pixels to its position in a
  1600 × 1200 buffer (40 × 30 tiles of 40 × 40 px) and returns a `ComposedImage`, interleaved RGB
  with read-only access to the bytes.
- **`PngImageFile.SaveAsync`** encodes the image with StbImageWriteSharp (public domain, fully
  managed, the counterpart of the decoder used for the tiles) straight into the output stream.
- **`OutputFile.WriteAtomicallyAsync`** is the one way every output file is written, the CSV and the
  PNG alike. It creates missing folders, writes to a temp file and renames it only when complete, so
  a failure never leaves a half-written file or destroys the previous one. Disk errors are reported
  as an `IOException` that names the file, because Windows' own message for a locked file
  ("Access to the path is denied.") doesn't.
- `PuzzlePipeline` runs steps 3–6 and returns the image; `PuzzleOutput` saves both files. By
  default they go to `output/` (one `.gitignore` rule), or to `--output` and `--image`.
- `AppFailure` maps the exceptions the app expects to a message and an exit code. A disk error is
  exit code 6. Anything unexpected still crashes visibly, because it's a bug.

## Result

The composed image shows a mosaic on grass: two orange tulips and the number **105** in blue
tiles, inside a blue frame. The 1px black border is kept, so the picture is exactly what was sliced.

The answer to the puzzle is **105**.

## Verification

- `Compose_TrueArrangement_ReproducesTheOriginalPicturePixelForPixel`: a synthetic picture is cut
  into shuffled tiles, and composing the true arrangement must reproduce every pixel of the
  original, frame included.
- `Compose_SwappedTiles_SwapsTheirPixels` checks placement offsets.
- `PngImageFile` round-trip tests: encode, decode with the tile decoder, and compare bytes. They
  also cover missing folders, overwriting, no leftover temp files, and cancellation.
- `OutputFile` tests: a failure halfway keeps the previous file, a file locked by another program
  gives a message with its path (Windows only; Linux doesn't lock open files), and invalid paths
  are rejected.
- Checked by hand on the real tiles: the default run (exit 0), the README example into a folder
  that doesn't exist yet (exit 0), and `solution.png` held open by another process (exit 6, with
  the file named in the message).
- On the real tiles, the regression test from step 5 pins the arrangement, so the image is pinned
  with it.
