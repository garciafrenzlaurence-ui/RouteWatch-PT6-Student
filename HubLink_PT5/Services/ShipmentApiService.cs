using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HubLink_PT5.Models;

namespace HubLink_PT5.Services;

public sealed class ShipmentFetchResult
{
    public bool IsSuccess { get; private init; }
    public string BranchCode { get; private init; } = string.Empty;
    public IReadOnlyList<Shipment> Shipments { get; private init; } = [];
    public string? ErrorMessage { get; private init; }

    public static ShipmentFetchResult Success(string branchCode, IReadOnlyList<Shipment> shipments) =>
        new() { IsSuccess = true, BranchCode = branchCode, Shipments = shipments };

    public static ShipmentFetchResult Failure(string message) =>
        new() { ErrorMessage = message };
}

public sealed class ShipmentApiService
{
    // Shorter than the test endpoint's 10-second delay.
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(5) };

    private static readonly string[] ValidStatuses = ["Pending", "InTransit", "Delivered", "Exception"];

    public async Task<ShipmentFetchResult> GetShipmentsAsync(
        string baseUrl,
        string branchCode,
        CancellationToken cancellationToken = default)
    {
        string branch = branchCode?.Trim() ?? string.Empty;
        if (branch.Length == 0)
        {
            return ShipmentFetchResult.Failure("Enter a branch code.");
        }

        if (!Uri.TryCreate(baseUrl?.Trim(), UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return ShipmentFetchResult.Failure("Enter a valid HTTP or HTTPS service address.");
        }

        // A service root gets the normal endpoint. A URL with a path
        // (such as a test-mode URL) is used exactly as entered.
        if (uri.AbsolutePath == "/" && uri.Query.Length == 0)
        {
            uri = new Uri(uri, $"api/shipments?branchCode={Uri.EscapeDataString(branch)}");
        }

        try
        {
            using HttpResponseMessage response =
                await Client.GetAsync(uri, cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return ShipmentFetchResult.Failure(
                    $"The service returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).");
            }

            string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            ShipmentResponse? payload = JsonSerializer.Deserialize<ShipmentResponse>(json);

            if (payload?.Shipments is null ||
                !HasShipmentsProperty(json) ||
                payload.BranchCode != branch ||
                !payload.Shipments.All(s => IsValid(s, branch)))
            {
                return ShipmentFetchResult.Failure(
                    "The service returned missing or unexpected shipment data.");
            }

            return ShipmentFetchResult.Success(payload.BranchCode, payload.Shipments);
        }
        catch (OperationCanceledException)
        {
            return ShipmentFetchResult.Failure(cancellationToken.IsCancellationRequested
                ? "The request was cancelled."
                : "The request timed out. Check the service and try again.");
        }
        catch (HttpRequestException)
        {
            return ShipmentFetchResult.Failure(
                "Could not complete the request. Check that the service is running and the address is correct.");
        }
        catch (JsonException)
        {
            return ShipmentFetchResult.Failure("The service returned invalid JSON.");
        }
    }

    private static bool HasShipmentsProperty(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("shipments", out _);
    }

    private static bool IsValid(Shipment? shipment, string branch) =>
        shipment is not null &&
        !string.IsNullOrWhiteSpace(shipment.TrackingNumber) &&
        shipment.BranchCode == branch &&
        !string.IsNullOrWhiteSpace(shipment.Origin) &&
        !string.IsNullOrWhiteSpace(shipment.Destination) &&
        ValidStatuses.Contains(shipment.Status) &&
        shipment.LastUpdatedUtc != default;
}