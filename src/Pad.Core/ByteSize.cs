using System.Globalization;

namespace Pad.Core;

public static class ByteSize
{
    /// <summary>"231 B", "1.5 KB", "64 KB", "1 MB" (1 KB = 1024 B).</summary>
    public static string Format(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => Scaled(bytes / 1024d, "KB"),
        _ => Scaled(bytes / (1024d * 1024), "MB"),
    };

    private static string Scaled(double value, string unit) =>
        Math.Round(value, 1).ToString("0.#", CultureInfo.InvariantCulture) + " " + unit;
}
