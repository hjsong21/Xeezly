namespace Xeezly.Core.Navigation;

public sealed class ImageSequence
{
    private readonly string[] _paths;

    private ImageSequence(string[] paths, int currentIndex)
    {
        _paths = paths;
        CurrentIndex = currentIndex;
    }

    public int Count => _paths.Length;

    public int CurrentIndex { get; private set; }

    public string? CurrentPath => CurrentIndex >= 0 ? _paths[CurrentIndex] : null;

    public static ImageSequence Create(
        IEnumerable<string> paths,
        string currentPath,
        IComparer<string>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(currentPath);

        comparer ??= NaturalFileNameComparer.CurrentCultureIgnoreCase;
        string[] sortedPaths = paths
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(comparer)
            .ToArray();

        int currentIndex = Array.FindIndex(
            sortedPaths,
            path => string.Equals(path, currentPath, StringComparison.OrdinalIgnoreCase));

        return new ImageSequence(sortedPaths, currentIndex);
    }

    public string? MovePrevious()
    {
        if (CurrentIndex > 0)
        {
            CurrentIndex--;
        }

        return CurrentPath;
    }

    public string? MoveNext()
    {
        if (CurrentIndex >= 0 && CurrentIndex < Count - 1)
        {
            CurrentIndex++;
        }

        return CurrentPath;
    }

    public string? MoveFirst()
    {
        if (Count > 0)
        {
            CurrentIndex = 0;
        }

        return CurrentPath;
    }

    public string? MoveLast()
    {
        if (Count > 0)
        {
            CurrentIndex = Count - 1;
        }

        return CurrentPath;
    }
}
