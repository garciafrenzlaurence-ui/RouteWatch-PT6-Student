using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HubLink_PT5.Models;

namespace HubLink_PT5.Services;

public sealed class CsvExportService
{
    public string BuildCsvContent(IEnumerable<Shipment> shipments)
    {
        ArgumentNullException.ThrowIfNull(shipments);

        var sb = new StringBuilder();
        sb.AppendLine("TrackingNumber,BranchCode,Origin,Destination,Status,LastUpdatedUtc");

        foreach (Shipment shipment in shipments)
        {
            string formattedTimestamp = shipment.LastUpdatedUtc
                .ToUniversalTime()
                .ToString("yyyy-MM-ddTHH:mm:ss'Z'", CultureInfo.InvariantCulture);

            sb.Append(EscapeCsvField(shipment.TrackingNumber)).Append(',');
            sb.Append(EscapeCsvField(shipment.BranchCode)).Append(',');
            sb.Append(EscapeCsvField(shipment.Origin)).Append(',');
            sb.Append(EscapeCsvField(shipment.Destination)).Append(',');
            sb.Append(EscapeCsvField(shipment.Status)).Append(',');
            sb.AppendLine(EscapeCsvField(formattedTimestamp));
        }

        return sb.ToString();
    }

    public async Task WriteCsvToStreamAsync(
        Stream destinationStream,
        IEnumerable<Shipment> shipments,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destinationStream);
        ArgumentNullException.ThrowIfNull(shipments);

        string csvContent = BuildCsvContent(shipments);

        // UTF-8 with BOM ensures Excel and other spreadsheet tools open special characters cleanly
        await using var writer = new StreamWriter(
            destinationStream,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
            leaveOpen: true);

        await writer.WriteAsync(csvContent.AsMemory(), cancellationToken).ConfigureAwait(false);
        await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    public static string EscapeCsvField(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        bool requiresQuotes = value.IndexOfAny([',', '"', '\r', '\n']) >= 0;
        if (!requiresQuotes)
        {
            return value;
        }

        string escaped = value.Replace("\"", "\"\"", StringComparison.Ordinal);
        return $"\"{escaped}\"";
    }
}