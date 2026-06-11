using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LaunchPad.Models;

namespace LaunchPad.ViewModels;

public class AppEntryViewModel
{
    public string Name { get; }
    public string Url { get; }
    public string ThumbnailRelativePath { get; }
    public ImageSource? ThumbnailSource { get; }

    public AppEntryViewModel(AppEntry entry, string basePath)
    {
        Name = entry.Name;
        Url = entry.Url;
        ThumbnailRelativePath = entry.Thumbnail;

        var thumbnailPath = Path.IsPathRooted(entry.Thumbnail)
            ? entry.Thumbnail
            : Path.Combine(basePath, entry.Thumbnail);

        if (File.Exists(thumbnailPath))
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(thumbnailPath, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 384; // 2x for crisp rendering at 192px display
            bitmap.EndInit();
            bitmap.Freeze();
            ThumbnailSource = bitmap;
        }
    }
}
