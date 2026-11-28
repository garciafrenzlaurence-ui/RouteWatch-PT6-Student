using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace HubLink_PT5.Models;

public sealed class ShipmentResponse
{
    [JsonPropertyName("branchCode")]
    public string BranchCode { get; set; } = string.Empty;

    [JsonPropertyName("shipments")]
    public List<Shipment> Shipments { get; set; } = [];
}