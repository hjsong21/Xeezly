using System.Globalization;
using Xeezly.Core.Navigation;

namespace Xeezly.Core.Tests.Navigation;

public sealed class ImageSequenceTests
{
    private static readonly NaturalFileNameComparer Comparer = new(CultureInfo.InvariantCulture);

    [Fact]
    public void CreateSortsNumericFileNamesNaturally()
    {
        string[] paths = ["image10.jpg", "image2.jpg", "image1.jpg"];

        ImageSequence sequence = ImageSequence.Create(paths, "image1.jpg", Comparer);

        Assert.Equal("image1.jpg", sequence.MoveFirst());
        Assert.Equal("image2.jpg", sequence.MoveNext());
        Assert.Equal("image10.jpg", sequence.MoveNext());
    }

    [Fact]
    public void CreateRemovesDuplicatePathsIgnoringCase()
    {
        string[] paths = ["A.jpg", "a.JPG", "B.jpg"];

        ImageSequence sequence = ImageSequence.Create(paths, "A.jpg", Comparer);

        Assert.Equal(2, sequence.Count);
    }

    [Fact]
    public void NavigationStopsAtSequenceBoundaries()
    {
        string[] paths = ["1.jpg", "2.jpg"];
        ImageSequence sequence = ImageSequence.Create(paths, "1.jpg", Comparer);

        Assert.Equal("1.jpg", sequence.MovePrevious());
        Assert.Equal("2.jpg", sequence.MoveLast());
        Assert.Equal("2.jpg", sequence.MoveNext());
    }

    [Fact]
    public void MissingCurrentPathKeepsSequenceUnselected()
    {
        string[] paths = ["1.jpg", "2.jpg"];

        ImageSequence sequence = ImageSequence.Create(paths, "missing.jpg", Comparer);

        Assert.Equal(-1, sequence.CurrentIndex);
        Assert.Null(sequence.CurrentPath);
    }

    [Fact]
    public void FirstAndLastSelectBoundariesFromUnselectedSequence()
    {
        string[] paths = ["1.jpg", "2.jpg", "3.jpg"];
        ImageSequence sequence = ImageSequence.Create(paths, "missing.jpg", Comparer);

        Assert.Equal("1.jpg", sequence.MoveFirst());
        Assert.Equal("3.jpg", sequence.MoveLast());
    }
}
