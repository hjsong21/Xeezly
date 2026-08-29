using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;

namespace Xeezly.Services;

internal sealed record ImageLoadResult(
    StorageFile File,
    BitmapImage Image,
    uint PixelWidth,
    uint PixelHeight,
    ulong FileSize);
