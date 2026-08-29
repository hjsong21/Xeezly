using Windows.Storage;
using Xeezly.Core.Navigation;

namespace Xeezly.Services;

internal sealed class FolderImageScanner
{
    private int _requestVersion;

    public async Task<ImageSequence?> ScanAsync(StorageFile currentFile)
    {
        ArgumentNullException.ThrowIfNull(currentFile);

        int requestVersion = Interlocked.Increment(ref _requestVersion);
        string currentPath = currentFile.Path;
        string? folderPath = Path.GetDirectoryName(currentPath);
        string[] paths = string.IsNullOrWhiteSpace(folderPath)
            ? [currentPath]
            : await Task.Run(() => EnumerateSupportedFiles(folderPath, currentPath));

        return requestVersion == Volatile.Read(ref _requestVersion)
            ? ImageSequence.Create(paths, currentPath)
            : null;
    }

    private static string[] EnumerateSupportedFiles(string folderPath, string fallbackPath)
    {
        try
        {
            return Directory
                .EnumerateFiles(folderPath, "*", SearchOption.TopDirectoryOnly)
                .Where(path => SupportedImageFormats.Contains(Path.GetExtension(path)))
                .ToArray();
        }
        catch (DirectoryNotFoundException)
        {
            return [fallbackPath];
        }
        catch (UnauthorizedAccessException)
        {
            return [fallbackPath];
        }
        catch (IOException)
        {
            return [fallbackPath];
        }
    }
}
