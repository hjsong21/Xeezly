using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage;

namespace Xeezly.Services;

internal sealed class ImageLoader
{
    private int _requestVersion;

    public async Task<ImageLoadResult?> LoadAsync(StorageFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        int requestVersion = Interlocked.Increment(ref _requestVersion);
        using var stream = await file.OpenReadAsync();
        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(stream);

        stream.Seek(0);
        var image = new BitmapImage();
        await image.SetSourceAsync(stream);

        if (requestVersion != Volatile.Read(ref _requestVersion))
        {
            return null;
        }

        Windows.Storage.FileProperties.BasicProperties properties = await file.GetBasicPropertiesAsync();
        return new ImageLoadResult(
            file,
            image,
            decoder.PixelWidth,
            decoder.PixelHeight,
            properties.Size);
    }
}
