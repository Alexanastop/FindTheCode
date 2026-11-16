using FindTheCode.Common;
using FindTheCode.Puzzle.Composing;
using StbImageWriteSharp;

namespace FindTheCode.Puzzle.Infrastructure;

/// <summary>
/// Saves a <see cref="ComposedImage"/> as PNG (StbImageWriteSharp: public domain, fully managed,
/// the writing counterpart of the decoder used for the tiles).
/// </summary>
internal static class PngImageFile
{
    /// <summary>Encodes straight into the output stream; written atomically through <see cref="OutputFile"/>.</summary>
    public static Task SaveAsync(ComposedImage image, string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);

        // A copy (~6 MB for 1600x1200) rather than reaching into the image's private buffer:
        // ComposedImage only exposes read-only bytes, and the encoder needs an array.
        var pixels = image.Rgb.ToArray();

        return OutputFile.WriteAtomicallyAsync(path, (stream, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            new ImageWriter().WritePng(pixels, image.Width, image.Height, ColorComponents.RedGreenBlue, stream);
            return Task.CompletedTask;
        }, cancellationToken);
    }
}
