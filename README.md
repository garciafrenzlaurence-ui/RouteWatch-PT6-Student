# RouteWatch — Performance Task 6

Repaired desktop application, xUnit test suite, verification record, and self-contained Windows x64 release for **ITSD81 (Performance Task 6)**.

---

## Prerequisites

* Windows x64
* .NET 10 SDK
* Visual Studio (with .NET desktop development workload) or .NET CLI

---

## Building and Running Tests

From the `RouteWatch-Starter` solution directory in PowerShell:

```powershell
dotnet restore RouteWatch.sln
dotnet build RouteWatch.sln
dotnet test RouteWatch.sln