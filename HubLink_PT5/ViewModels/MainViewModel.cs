using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HubLink_PT5.Models;
using HubLink_PT5.Services;

namespace HubLink_PT5.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public static IReadOnlyList<string> StatusFilterOptions { get; } =
    [
        "All",
        "Pending",
        "InTransit",
        "Delivered",
        "Exception"
    ];

    private readonly ShipmentApiService _apiService;
    private readonly CsvExportService _csvExportService;
    private readonly List<Shipment> _allShipments = [];
    private CancellationTokenSource? _loadCts;

    public MainViewModel()
        : this(new ShipmentApiService(), new CsvExportService())
    {
    }

    public MainViewModel(ShipmentApiService apiService, CsvExportService csvExportService)
    {
        _apiService = apiService ?? throw new ArgumentNullException(nameof(apiService));
        _csvExportService = csvExportService ?? throw new ArgumentNullException(nameof(csvExportService));
    }

    [ObservableProperty]
    public partial string BaseUrl { get; set; } = "http://127.0.0.1:5081";

    [ObservableProperty]
    public partial string BranchCode { get; set; } = "BR-001";

    [ObservableProperty]
    public partial string SelectedStatusFilter { get; set; } = "All";

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial bool HasError { get; set; }

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = "Ready. Click Refresh or load branch shipments.";

    [ObservableProperty]
    public partial int TotalCount { get; set; }

    [ObservableProperty]
    public partial int PendingCount { get; set; }

    [ObservableProperty]
    public partial int InTransitCount { get; set; }

    [ObservableProperty]
    public partial int DeliveredCount { get; set; }

    [ObservableProperty]
    public partial int ExceptionCount { get; set; }

    public ObservableCollection<Shipment> DisplayedShipments { get; } = [];

    public bool HasDisplayedShipments => DisplayedShipments.Count > 0;

    public bool ShowEmptyState => !IsBusy && !HasError && !HasDisplayedShipments;

    partial void OnSelectedStatusFilterChanged(string value)
    {
        ApplyFilterAndRefreshCollection();

        if (_allShipments.Count > 0)
        {
            HasError = false;
            StatusMessage = $"Showing {DisplayedShipments.Count} of {_allShipments.Count} shipment(s).";
        }
    }
    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowEmptyState));
        LoadShipmentsCommand.NotifyCanExecuteChanged();
        ExportCsvCommand.NotifyCanExecuteChanged();
    }

    partial void OnHasErrorChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    private bool CanLoadShipments() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanLoadShipments))]
    public async Task LoadShipmentsAsync()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = new CancellationTokenSource();

        IsBusy = true;
        HasError = false;
        StatusMessage = $"Loading shipments for {BranchCode.Trim()}...";

        try
        {
            ShipmentFetchResult result = await _apiService.GetShipmentsAsync(
                BaseUrl,
                BranchCode,
                _loadCts.Token);

            if (!result.IsSuccess)
            {
                _allShipments.Clear();
                RecalculateSummaries();
                ApplyFilterAndRefreshCollection();
                HasError = true;
                StatusMessage = result.ErrorMessage ?? "Failed to load shipments.";
                return;
            }

            _allShipments.Clear();
            _allShipments.AddRange(result.Shipments);
            RecalculateSummaries();
            ApplyFilterAndRefreshCollection();

            HasError = false;
            StatusMessage = _allShipments.Count == 0
                ? $"No shipments found for branch {result.BranchCode}."
                : $"Loaded {_allShipments.Count} shipment(s) for branch {result.BranchCode}.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> ExportDisplayedShipmentsToStreamAsync(
        Stream destinationStream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destinationStream);

        if (DisplayedShipments.Count == 0)
        {
            HasError = true;
            StatusMessage = "No displayed shipments available to export.";
            return false;
        }

        IsBusy = true;
        try
        {
            await _csvExportService.WriteCsvToStreamAsync(
                destinationStream,
                DisplayedShipments,
                cancellationToken);

            HasError = false;
            StatusMessage = $"Exported {DisplayedShipments.Count} shipment(s) to CSV.";
            return true;
        }
        catch (Exception ex)
        {
            HasError = true;
            StatusMessage = $"CSV export failed: {ex.Message}";
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanExportCsv() => !IsBusy && HasDisplayedShipments;

    [RelayCommand(CanExecute = nameof(CanExportCsv))]
    private void ExportCsv()
    {
        StatusMessage = $"Ready to export {DisplayedShipments.Count} displayed shipment(s).";
    }

    private void RecalculateSummaries()
    {
        TotalCount = _allShipments.Count;
        PendingCount = _allShipments.Count(s => string.Equals(s.Status, "Pending", StringComparison.OrdinalIgnoreCase));
        InTransitCount = _allShipments.Count(s => string.Equals(s.Status, "InTransit", StringComparison.OrdinalIgnoreCase));
        DeliveredCount = _allShipments.Count(s => string.Equals(s.Status, "Delivered", StringComparison.OrdinalIgnoreCase));
        ExceptionCount = _allShipments.Count(s => string.Equals(s.Status, "Exception", StringComparison.OrdinalIgnoreCase));
    }

    private void ApplyFilterAndRefreshCollection()
    {
        IEnumerable<Shipment> filtered = string.IsNullOrWhiteSpace(SelectedStatusFilter) ||
                                       string.Equals(SelectedStatusFilter, "All", StringComparison.OrdinalIgnoreCase)
            ? _allShipments
            : _allShipments.Where(s => string.Equals(s.Status, SelectedStatusFilter, StringComparison.OrdinalIgnoreCase));

        DisplayedShipments.Clear();
        foreach (Shipment item in filtered)
        {
            DisplayedShipments.Add(item);
        }

        OnPropertyChanged(nameof(HasDisplayedShipments));
        OnPropertyChanged(nameof(ShowEmptyState));
        ExportCsvCommand.NotifyCanExecuteChanged();
    }
}