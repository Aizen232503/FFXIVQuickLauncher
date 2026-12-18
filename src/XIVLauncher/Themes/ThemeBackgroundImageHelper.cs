using System.IO;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

namespace XIVLauncher.Themes;

internal static class ThemeBackgroundImageHelper
{
    private const string BACKGROUND_DIRECTORY_NAME = "themeBackgrounds";
    private const int    MAX_DECODE_EDGE           = 1920;

    public static string? ResolveImagePath(string? configuredPath, string? roamingPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
            return null;

        if (Path.IsPathRooted(configuredPath))
            return configuredPath;

        return string.IsNullOrWhiteSpace(roamingPath) ? null : Path.Combine(roamingPath, configuredPath);
    }

    public static BitmapSource LoadBitmap(string filePath)
    {
        using var stream  = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var       decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        var       frame   = decoder.Frames.FirstOrDefault() ?? throw new InvalidOperationException("无法读取图片帧。");

        var pixelWidth  = frame.PixelWidth;
        var pixelHeight = frame.PixelHeight;
        if (pixelWidth <= 0 || pixelHeight <= 0)
            throw new InvalidOperationException("图片尺寸无效。");

        stream.Position = 0;

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption  = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;

        if (Math.Max(pixelWidth, pixelHeight) > MAX_DECODE_EDGE)
        {
            if (pixelWidth >= pixelHeight)
                bitmap.DecodePixelWidth = MAX_DECODE_EDGE;
            else
                bitmap.DecodePixelHeight = MAX_DECODE_EDGE;
        }

        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    public static void ValidateImage(string filePath) =>
        _ = LoadBitmap(filePath);

    public static string SaveManagedCopy(string sourceFilePath, string roamingPath, bool cleanupOldFiles = true)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            throw new FileNotFoundException("背景图片文件不存在。", sourceFilePath);

        ValidateImage(sourceFilePath);

        var bytes     = File.ReadAllBytes(sourceFilePath);
        var hashHex   = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()[..12];
        var extension = Path.GetExtension(sourceFilePath);
        extension = string.IsNullOrWhiteSpace(extension) ? ".png" : extension.ToLowerInvariant();

        var directory = Path.Combine(roamingPath, BACKGROUND_DIRECTORY_NAME);
        Directory.CreateDirectory(directory);

        var fileName   = $"bg-{hashHex}{extension}";
        var targetPath = Path.Combine(directory, fileName);

        if (!string.Equals(Path.GetFullPath(sourceFilePath), Path.GetFullPath(targetPath), StringComparison.OrdinalIgnoreCase))
            File.WriteAllBytes(targetPath, bytes);

        var relativePath = Path.Combine(BACKGROUND_DIRECTORY_NAME, fileName);
        if (cleanupOldFiles)
            CleanupManagedImages(roamingPath, relativePath);

        return relativePath;
    }

    public static void CleanupManagedImages(string roamingPath, string? keepRelativePath = null)
    {
        if (string.IsNullOrWhiteSpace(roamingPath))
            return;

        var directory = Path.Combine(roamingPath, BACKGROUND_DIRECTORY_NAME);
        if (!Directory.Exists(directory))
            return;

        var keepFullPath = ResolveImagePath(keepRelativePath, roamingPath);

        foreach (var file in Directory.GetFiles(directory))
        {
            if (keepFullPath != null &&
                string.Equals(Path.GetFullPath(file), Path.GetFullPath(keepFullPath), StringComparison.OrdinalIgnoreCase))
                continue;

            try
            {
                File.Delete(file);
            }
            catch
            {
                // 忽略清理旧背景图失败
            }
        }
    }
}
