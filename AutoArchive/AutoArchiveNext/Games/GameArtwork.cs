using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SteamTool;

namespace AutoArchiveNext.Games;

public sealed partial class GameServices
{
    private sealed record Picture(string Path, int Width, int Height);

    public string ImportCover(string sourceFile)
    {
        var picture = ReadPicture(sourceFile)
            ?? throw new InvalidDataException("无法读取这张图片，请选择有效的 JPG 或 PNG 文件。");
        return SavePicture(picture, $"{Guid.NewGuid():N}.jpg");
    }

    private (string Cover, string Hero) SteamArtwork(string appId)
    {
        string cache = Path.Combine(Steam.steamPath, "appcache", "librarycache");
        if (!Directory.Exists(cache))
            return ("", "");

        try
        {
            // 旧缓存以 AppId 为文件名前缀，新缓存的图片可能只有哈希文件名。
            var files = Directory.EnumerateFiles(cache, appId + "_*");
            var folder = Path.Combine(cache, appId);
            if (Directory.Exists(folder))
                files = files.Concat(Directory.EnumerateFiles(folder));

            var pictures = files.Where(file => !Path.GetFileName(file).Contains("logo", StringComparison.OrdinalIgnoreCase))
                .Select(ReadPicture).OfType<Picture>().OrderByDescending(p => p.Width).ToArray();
            var cover = pictures.FirstOrDefault(p => p.Height > p.Width);
            var hero = pictures.FirstOrDefault(p => p.Width >= 1.5 * p.Height);
            return (SteamPicture(cover, $"steam-{appId}-cover.jpg"), SteamPicture(hero, $"steam-{appId}-hero.jpg"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ("", "");
        }
    }

    private string SteamPicture(Picture? picture, string name)
    {
        if (picture == null)
            return "";
        try
        {
            return File.Exists(Path.Combine(imagesRoot, name)) ? name : SavePicture(picture, name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException or COMException)
        {
            return "";
        }
    }

    private static Picture? ReadPicture(string file)
    {
        if (Path.GetExtension(file).ToLowerInvariant() is not (".jpg" or ".jpeg" or ".png" or ".bmp" or ".webp"))
            return null;
        try
        {
            using var stream = File.OpenRead(file);
            var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
            return new Picture(file, frame.PixelWidth, frame.PixelHeight);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException or COMException)
        {
            return null;
        }
    }

    private string SavePicture(Picture picture, string name)
    {
        using var stream = File.OpenRead(picture.Path);
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        if (picture.Width > picture.Height)
            image.DecodePixelWidth = Math.Min(picture.Width, 1920);
        else
            image.DecodePixelHeight = Math.Min(picture.Height, 900);
        image.EndInit();

        var jpeg = new JpegBitmapEncoder { QualityLevel = 90 };
        jpeg.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(image, PixelFormats.Bgr24, null, 0)));
        using var output = new MemoryStream();
        jpeg.Save(output);
        File.WriteAllBytes(Path.Combine(imagesRoot, name), output.ToArray());
        return name;
    }
}
