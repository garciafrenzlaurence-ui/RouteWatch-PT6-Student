using System.Net;
using RouteWatch.Core;
using Xunit;

namespace RouteWatch.Tests;

public sealed class ShipmentTests
{
    private const string BaseUrl = "http://localhost:5080";

    [Fact]
    public async Task TC01()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");

        var count = await env.Service.RefreshAsync(BaseUrl, "BR-001");
        var stored = await env.Service.GetBranchAsync("BR-001");

        Assert.Equal(2, count);
        Assert.NotNull(env.Handler.LastRequest);
        Assert.Contains("branchCode=BR-001", env.Handler.LastRequest!.Query);
        Assert.Equal(2, stored.Count);
        Assert.All(stored, s => Assert.Equal("BR-001", s.BranchCode));

        var snapshot = stored.Select(s => (s.TrackingNumber, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc)).ToList();
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await Assert.ThrowsAsync<InvalidDataException>(() => env.Service.RefreshAsync(BaseUrl, "BR-002"));

        var afterMismatch = await env.Service.GetBranchAsync("BR-001");
        var afterMismatchSnapshot = afterMismatch.Select(s => (s.TrackingNumber, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc)).ToList();
        Assert.Equal(snapshot, afterMismatchSnapshot);
    }

    [Fact]
    public async Task TC02()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");

        var before = (await env.Service.GetBranchAsync("BR-001"))
            .Select(s => (s.TrackingNumber, s.BranchCode, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc))
            .ToList();

        env.Handler.Status = HttpStatusCode.InternalServerError;
        env.Handler.Body = """{"branchCode":"BR-001","shipments":[]}""";

        await Assert.ThrowsAsync<HttpRequestException>(() => env.Service.RefreshAsync(BaseUrl, "BR-001"));

        var after = (await env.Service.GetBranchAsync("BR-001"))
            .Select(s => (s.TrackingNumber, s.BranchCode, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc))
            .ToList();

        Assert.Equal(before, after);
    }

    [Fact]
    public async Task TC03()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");

        var before = (await env.Service.GetBranchAsync("BR-001"))
            .Select(s => (s.TrackingNumber, s.BranchCode, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc))
            .ToList();

        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("invalid.json");

        await Assert.ThrowsAsync<InvalidDataException>(() => env.Service.RefreshAsync(BaseUrl, "BR-001"));

        var after = (await env.Service.GetBranchAsync("BR-001"))
            .Select(s => (s.TrackingNumber, s.BranchCode, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc))
            .ToList();

        Assert.Equal(before, after);
    }

    [Fact]
    public async Task TC04()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Status = HttpStatusCode.OK;

        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");

        var afterInitial = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(2, afterInitial.Count);
        Assert.Equal(afterInitial.Count, afterInitial.Select(x => x.TrackingNumber).Distinct().Count());

        env.Handler.Body = TestEnvironment.Fixture("branch-001-update.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");

        var afterUpdate = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(3, afterUpdate.Count);
        Assert.Contains(afterUpdate, x => x.TrackingNumber == "TRACK-02");
        Assert.Contains(afterUpdate, x => x.TrackingNumber == "TRACK-03");

        var track01 = Assert.Single(afterUpdate, x => x.TrackingNumber == "TRACK-01");
        Assert.NotEqual("Pending", track01.Status);

        env.Handler.Body = TestEnvironment.Fixture("empty-001.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");

        var afterEmpty = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(afterUpdate.Count, afterEmpty.Count);
        Assert.Equal(afterUpdate.Select(x => x.TrackingNumber), afterEmpty.Select(x => x.TrackingNumber));
    }

    [Fact]
    public async Task TC05()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Status = HttpStatusCode.OK;

        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");

        env.Handler.Body = TestEnvironment.Fixture("branch-002.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-002");

        var br001 = await env.Service.GetBranchAsync("BR-001");
        var br002 = await env.Service.GetBranchAsync("BR-002");

        Assert.All(br001, s => Assert.Equal("BR-001", s.BranchCode));
        Assert.All(br002, s => Assert.Equal("BR-002", s.BranchCode));

        var br001Track01 = Assert.Single(br001, s => s.TrackingNumber == "TRACK-01");
        var br002Track01 = Assert.Single(br002, s => s.TrackingNumber == "TRACK-01");
        Assert.NotEqual(br001Track01.Origin, br002Track01.Origin);

        var summary001 = ShipmentReports.Summarize(br001);
        var summary002 = ShipmentReports.Summarize(br002);
        Assert.Equal(br001.Count, summary001.Total);
        Assert.Equal(br002.Count, summary002.Total);
    }

    [Fact]
    public async Task TC06()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");

        var allStored = await env.Service.GetBranchAsync("BR-001");
        var fullSummary = ShipmentReports.Summarize(allStored);

        var filteredInTransit = ShipmentReports.Filter(allStored, "InTransit");
        Assert.NotEmpty(filteredInTransit);
        Assert.All(filteredInTransit, s => Assert.Equal("InTransit", s.Status));

        var summaryWhileFiltered = ShipmentReports.Summarize(allStored);
        Assert.Equal(fullSummary, summaryWhileFiltered);

        var restoredAll = ShipmentReports.Filter(allStored, "All");
        Assert.Equal(allStored.Count, restoredAll.Count);
        Assert.Equal(fullSummary, ShipmentReports.Summarize(restoredAll));
    }

    [Fact]
    public void TC07()
    {
        var ts = new DateTimeOffset(2026, 11, 10, 8, 30, 0, TimeSpan.Zero);
        Shipment[] displayed =
        [
            new()
            {
                TrackingNumber = "TRK-10",
                BranchCode = "BR-001",
                Origin = "Butuan, Agusan del Norte",
                Destination = "Depot \"North\"",
                Status = "Exception",
                LastUpdatedUtc = ts
            },
            new()
            {
                TrackingNumber = "TRK-11",
                BranchCode = "BR-001",
                Origin = "Cagayan de Oro",
                Destination = "Line 1\nLine 2",
                Status = "InTransit",
                LastUpdatedUtc = ts
            }
        ];

        var csv = ShipmentReports.Csv(displayed);
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("TrackingNumber,Origin,Destination,Status,LastUpdatedUtc", lines[0]);
        Assert.Contains("\"Butuan, Agusan del Norte\"", csv);
        Assert.Contains("\"Depot \"\"North\"\"\"", csv);
        Assert.Contains("\"Line 1\nLine 2\"", csv);
        Assert.Contains("2026-11-10T08:30:00Z", csv);
    }

    [Fact]
    public async Task TC08()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");

        var expected = (await env.Service.GetBranchAsync("BR-001"))
            .Select(s => (s.TrackingNumber, s.BranchCode, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc))
            .ToList();

        await using var reopenedDb = new ShipmentDb(env.Options);
        var reopenedService = new ShipmentService(new HttpClient(), env.Options);
        var reopenedRecords = await reopenedService.GetBranchAsync("BR-001");

        var actual = reopenedRecords
            .Select(s => (s.TrackingNumber, s.BranchCode, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc))
            .ToList();

        Assert.NotEmpty(actual);
        Assert.Equal(expected, actual);
    }
}