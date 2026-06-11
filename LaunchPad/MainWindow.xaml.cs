using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LaunchPad.Models;
using LaunchPad.ViewModels;

namespace LaunchPad;

public partial class MainWindow : Window
{
    private static readonly string ConfigPath = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "apps.json");

    private static readonly string ThumbnailDir = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "thumbnails");

    private ObservableCollection<AppEntryViewModel> _apps = new();
    private Point _dragStartPoint;
    private bool _isDragging;
    private AppEntryViewModel? _draggedItem;

    public MainWindow()
    {
        InitializeComponent();
        LoadApps();
    }

    private void LoadApps()
    {
        if (!File.Exists(ConfigPath))
        {
            CreateSampleConfig();
        }

        try
        {
            var json = File.ReadAllText(ConfigPath);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var config = JsonSerializer.Deserialize<AppConfig>(json, options);

            _apps.Clear();
            if (config?.Apps is not null)
            {
                var basePath = Path.GetDirectoryName(ConfigPath) ?? string.Empty;
                foreach (var app in config.Apps)
                {
                    _apps.Add(new AppEntryViewModel(app, basePath));
                }
            }

            AppItemsControl.ItemsSource = _apps;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading apps configuration:\n{ex.Message}",
                "Launch Pad", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SaveApps()
    {
        try
        {
            var config = new AppConfig();
            foreach (var vm in _apps)
            {
                config.Apps.Add(new AppEntry
                {
                    Name = vm.Name,
                    Url = vm.Url,
                    Thumbnail = vm.ThumbnailRelativePath
                });
            }

            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(config, options);
            File.WriteAllText(ConfigPath, json);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving apps configuration:\n{ex.Message}",
                "Launch Pad", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CreateSampleConfig()
    {
        var sample = new AppConfig
        {
            Apps = new List<AppEntry>
            {
                new() { Name = "Google", Url = "https://www.google.com", Thumbnail = "thumbnails/google.png" },
                new() { Name = "GitHub", Url = "https://github.com", Thumbnail = "thumbnails/github.png" },
                new() { Name = "YouTube", Url = "https://www.youtube.com", Thumbnail = "thumbnails/youtube.png" }
            }
        };

        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(sample, options);
        File.WriteAllText(ConfigPath, json);

        if (!Directory.Exists(ThumbnailDir))
        {
            Directory.CreateDirectory(ThumbnailDir);
        }
    }

    private void AddApp_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddAppDialog();
        dialog.Owner = this;

        if (dialog.ShowDialog() == true)
        {
            var basePath = Path.GetDirectoryName(ConfigPath) ?? string.Empty;

            // Copy thumbnail to thumbnails folder if it's from elsewhere
            var thumbnailRelPath = dialog.ThumbnailPath;
            if (!string.IsNullOrEmpty(dialog.ThumbnailPath) && File.Exists(dialog.ThumbnailPath))
            {
                if (!Directory.Exists(ThumbnailDir))
                {
                    Directory.CreateDirectory(ThumbnailDir);
                }

                var fileName = Path.GetFileName(dialog.ThumbnailPath);
                var destPath = Path.Combine(ThumbnailDir, fileName);

                // Avoid overwriting — append guid if file exists
                if (File.Exists(destPath))
                {
                    var nameNoExt = Path.GetFileNameWithoutExtension(fileName);
                    var ext = Path.GetExtension(fileName);
                    fileName = $"{nameNoExt}_{Guid.NewGuid():N}{ext}";
                    destPath = Path.Combine(ThumbnailDir, fileName);
                }

                File.Copy(dialog.ThumbnailPath, destPath);
                thumbnailRelPath = $"thumbnails/{fileName}";
            }

            var entry = new AppEntry
            {
                Name = dialog.AppName,
                Url = dialog.AppUrl,
                Thumbnail = thumbnailRelPath
            };

            _apps.Add(new AppEntryViewModel(entry, basePath));
            SaveApps();
        }
    }

    private void AppItem_Click(object sender, MouseButtonEventArgs e)
    {
        if (_isDragging) return;

        if (sender is FrameworkElement element && element.DataContext is AppEntryViewModel vm)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = vm.Url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open URL:\n{ex.Message}",
                    "Launch Pad", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    private void EditApp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem &&
            menuItem.Parent is ContextMenu contextMenu &&
            contextMenu.PlacementTarget is FrameworkElement element &&
            element.DataContext is AppEntryViewModel vm)
        {
            var index = _apps.IndexOf(vm);
            if (index < 0) return;

            var basePath = Path.GetDirectoryName(ConfigPath) ?? string.Empty;

            // Resolve the full thumbnail path for preview
            var fullThumbPath = Path.IsPathRooted(vm.ThumbnailRelativePath)
                ? vm.ThumbnailRelativePath
                : Path.Combine(basePath, vm.ThumbnailRelativePath);

            var dialog = new AddAppDialog();
            dialog.Owner = this;
            dialog.SetEditMode(vm.Name, vm.Url, fullThumbPath, vm.ThumbnailRelativePath);

            if (dialog.ShowDialog() == true)
            {
                // Determine thumbnail relative path
                var thumbnailRelPath = dialog.ThumbnailPath;

                // If a new file was picked (different from the original full path), copy it
                if (!string.IsNullOrEmpty(dialog.ThumbnailPath) &&
                    File.Exists(dialog.ThumbnailPath) &&
                    !string.Equals(dialog.ThumbnailPath, fullThumbPath, StringComparison.OrdinalIgnoreCase))
                {
                    if (!Directory.Exists(ThumbnailDir))
                    {
                        Directory.CreateDirectory(ThumbnailDir);
                    }

                    var fileName = Path.GetFileName(dialog.ThumbnailPath);
                    var destPath = Path.Combine(ThumbnailDir, fileName);

                    if (File.Exists(destPath))
                    {
                        var nameNoExt = Path.GetFileNameWithoutExtension(fileName);
                        var ext = Path.GetExtension(fileName);
                        fileName = $"{nameNoExt}_{Guid.NewGuid():N}{ext}";
                        destPath = Path.Combine(ThumbnailDir, fileName);
                    }

                    File.Copy(dialog.ThumbnailPath, destPath);
                    thumbnailRelPath = $"thumbnails/{fileName}";
                }
                else if (string.Equals(dialog.ThumbnailPath, fullThumbPath, StringComparison.OrdinalIgnoreCase))
                {
                    // Thumbnail unchanged, keep original relative path
                    thumbnailRelPath = vm.ThumbnailRelativePath;
                }

                var updatedEntry = new AppEntry
                {
                    Name = dialog.AppName,
                    Url = dialog.AppUrl,
                    Thumbnail = thumbnailRelPath
                };

                _apps[index] = new AppEntryViewModel(updatedEntry, basePath);
                SaveApps();
            }
        }
    }

    private void DeleteApp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem menuItem &&
            menuItem.Parent is ContextMenu contextMenu &&
            contextMenu.PlacementTarget is FrameworkElement element &&
            element.DataContext is AppEntryViewModel vm)
        {
            var result = MessageBox.Show($"Remove \"{vm.Name}\" from Launch Pad?",
                "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _apps.Remove(vm);
                SaveApps();
            }
        }
    }

    // Drag-and-drop reordering
    private void AppItem_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
        _isDragging = false;
    }

    private void AppItem_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;

        var currentPos = e.GetPosition(null);
        var diff = _dragStartPoint - currentPos;

        if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            if (sender is FrameworkElement element && element.DataContext is AppEntryViewModel vm)
            {
                _isDragging = true;
                _draggedItem = vm;
                DragDrop.DoDragDrop(element, vm, DragDropEffects.Move);
                _isDragging = false;
            }
        }
    }

    private void AppItem_DragEnter(object sender, DragEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            var border = FindParentBorder(element);
            if (border != null)
            {
                border.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#89B4FA"));
                border.BorderThickness = new Thickness(2);
            }
        }
        e.Handled = true;
    }

    private void AppItem_DragLeave(object sender, DragEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            var border = FindParentBorder(element);
            if (border != null)
            {
                border.BorderBrush = null;
                border.BorderThickness = new Thickness(0);
            }
        }
        e.Handled = true;
    }

    private void AppItem_Drop(object sender, DragEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            var border = FindParentBorder(element);
            if (border != null)
            {
                border.BorderBrush = null;
                border.BorderThickness = new Thickness(0);
            }

            if (element.DataContext is AppEntryViewModel targetVm && _draggedItem != null && _draggedItem != targetVm)
            {
                var oldIndex = _apps.IndexOf(_draggedItem);
                var newIndex = _apps.IndexOf(targetVm);

                if (oldIndex >= 0 && newIndex >= 0)
                {
                    _apps.Move(oldIndex, newIndex);
                    SaveApps();
                }
            }
        }

        _draggedItem = null;
        e.Handled = true;
    }

    private static Border? FindParentBorder(DependencyObject element)
    {
        if (element is Border border) return border;

        var parent = VisualTreeHelper.GetParent(element);
        while (parent != null)
        {
            if (parent is Border b) return b;
            parent = VisualTreeHelper.GetParent(parent);
        }
        return null;
    }
}
