using System;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace LaunchPad;

public partial class AddAppDialog : Window
{
    public string AppName { get; private set; } = string.Empty;
    public string AppUrl { get; private set; } = string.Empty;
    public string ThumbnailPath { get; private set; } = string.Empty;

    /// <summary>
    /// If true, the dialog is in edit mode (pre-filled with existing values).
    /// </summary>
    public bool IsEditMode { get; private set; }

    public AddAppDialog()
    {
        InitializeComponent();
        NameTextBox.Focus();
    }

    /// <summary>
    /// Configure the dialog for editing an existing app entry.
    /// </summary>
    public void SetEditMode(string name, string url, string thumbnailPath, string thumbnailDisplayPath)
    {
        IsEditMode = true;
        Title = "Edit App";

        AppName = name;
        AppUrl = url;
        ThumbnailPath = thumbnailPath;

        NameTextBox.Text = name;
        UrlTextBox.Text = url;
        ThumbnailTextBox.Text = thumbnailDisplayPath;

        // Load preview if thumbnail exists
        if (!string.IsNullOrEmpty(thumbnailPath) && System.IO.File.Exists(thumbnailPath))
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(thumbnailPath, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 384;
                bitmap.EndInit();
                bitmap.Freeze();
                PreviewImage.Source = bitmap;
            }
            catch
            {
                // Silently fail preview
            }
        }
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Thumbnail Image",
            Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|All Files|*.*"
        };

        if (dialog.ShowDialog() == true)
        {
            ThumbnailPath = dialog.FileName;
            ThumbnailTextBox.Text = dialog.FileName;

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(dialog.FileName, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 384;
                bitmap.EndInit();
                bitmap.Freeze();
                PreviewImage.Source = bitmap;
            }
            catch
            {
                // Silently fail preview
            }
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            MessageBox.Show("Please enter a name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            NameTextBox.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(UrlTextBox.Text))
        {
            MessageBox.Show("Please enter a URL.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            UrlTextBox.Focus();
            return;
        }

        AppName = NameTextBox.Text.Trim();
        AppUrl = UrlTextBox.Text.Trim();

        // Ensure URL has a scheme
        if (!AppUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !AppUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            AppUrl = "https://" + AppUrl;
        }

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
