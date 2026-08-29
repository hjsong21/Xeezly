namespace Xeezly.Services;

internal static class SupportedImageFormats
{
    public static IReadOnlyList<string> FilePickerTypes { get; } =
    [
        ".jpg",
        ".jpeg",
        ".png",
        ".bmp",
        ".gif",
        ".tif",
        ".tiff",
        ".ico",
        ".jxr",
    ];

    public static bool Contains(string extension)
    {
        return FilePickerTypes.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }
}
