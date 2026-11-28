using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using HubLink_PT5.ViewModels;

namespace HubLink_PT5.Views;

public partial class MainWindow : Window
{
    private bool _isExporting;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        if (_isExporting ||
            DataContext is not MainViewModel viewModel ||
            viewModel.IsBusy ||
            !viewModel.HasDisplayedShipments)
        {
            return;
        }

        _isExporting = true;
        try
        {
            IStorageFile? file = await StorageProvider.SaveFilePickerAsync(
                new FilePickerSaveOptions
                {
                    Title = "Export shipments",
                    SuggestedFileName = "shipments.csv",
                    DefaultExtension = "csv",
                    FileTypeChoices =
                    [
                        new FilePickerFileType("CSV file") { Patterns = ["*.csv"] }
                    ]
                });

            if (file is null)
            {
                return; // The user cancelled.
            }

            await using Stream stream = await file.OpenWriteAsync();
            if (stream.CanSeek)
            {
                stream.SetLength(0); // Remove old content.
            }

            await viewModel.ExportDisplayedShipmentsToStreamAsync(stream);
        }
        catch (Exception ex)
        {
            viewModel.HasError = true;
            viewModel.StatusMessage = $"CSV export failed: {ex.Message}";
        }
        finally
        {
            _isExporting = false;
        }
    }
}