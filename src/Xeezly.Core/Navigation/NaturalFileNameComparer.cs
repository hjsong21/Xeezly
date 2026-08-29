using System.Globalization;

namespace Xeezly.Core.Navigation;

public sealed class NaturalFileNameComparer : IComparer<string>
{
    public static NaturalFileNameComparer CurrentCultureIgnoreCase { get; } = new(CultureInfo.CurrentCulture);

    private readonly CompareInfo _compareInfo;

    public NaturalFileNameComparer(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        _compareInfo = culture.CompareInfo;
    }

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        int naturalResult = _compareInfo.Compare(
            x,
            y,
            CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

        return naturalResult != 0
            ? naturalResult
            : StringComparer.Ordinal.Compare(x, y);
    }
}
