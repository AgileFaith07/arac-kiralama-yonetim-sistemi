using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using AracKiralamaYonetimSistemi.ViewModels;

namespace AracKiralamaYonetimSistemi.Views;

/// <summary>
/// Yönetici araç filosu ekranının arka plan kod sınıfı; yerel fotoğraf dosya seçicisini yönetir.
/// </summary>
public partial class AdminFleetView : UserControl
{
    public AdminFleetView()
    {
        InitializeComponent();
    }

    private async void OnSelectPhotoClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Araç Fotoğrafı Seç",
            AllowMultiple = false,
            FileTypeFilter = new[] { FilePickerFileTypes.ImageAll }
        });

        var localPath = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrWhiteSpace(localPath) && DataContext is AdminFleetViewModel vm)
        {
            vm.ApplySelectedPhoto(localPath);
        }
    }
}