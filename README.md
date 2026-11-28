# HubLink - Regional Logistics Data Exchange

ITSD81 Performance Task 5. An Avalonia desktop client that retrieves branch shipments from a REST API, filters and summarizes them, and exports the displayed records to CSV.

## Members
- Frenz Laurence A. Garcia
- Castañares, Katrina Dy

## Requirements
- .NET 10 SDK
- NuGet access to restore packages (Avalonia 12.1.1, CommunityToolkit.Mvvm 8.4.2)
- The instructor-provided HubLink API (the local server package is for Windows x64 and is not included in this repository)

## Start the API (local server package)
1. Extract the entire ZIP.
2. Run `Start-HubLink-5081.cmd` and keep its window open.

The app defaults to `http://127.0.0.1:5081`. If you use `Start-HubLink.cmd` (port 5080) or another instructor-provided address, enter that address in the app.

## Restore and run
From the repository root:

    dotnet restore .\HubLink_PT5\HubLink_PT5.csproj
    dotnet run --project .\HubLink_PT5\HubLink_PT5.csproj

## Configure and use
1. Enter the **Service address** and **Branch code** (default `BR-001`). No code changes are needed.
2. Click **Refresh** to load shipments.
3. Use **Status** to filter the list. The summary counts always cover the whole branch.
4. Click **Export CSV** to save the displayed records.

CSV columns: `TrackingNumber,Origin,Destination,Status,LastUpdatedUtc`

## Test modes
Temporarily enter a complete URL as the service address, and use the same branch code in the branch field:

    http://127.0.0.1:5081/api/test/shipments?branchCode=BR-001&mode=server-error

Modes used for error testing: `bad-request`, `server-error`, `invalid-json`, `delay`. The app times out after 5 seconds. Restore the normal address afterward.

## AI assistance
AI assistance (Claude and Gemini) was used substantially for the models, API service, ViewModel, CSV export, user interface, documentation, debugging and testing guidance