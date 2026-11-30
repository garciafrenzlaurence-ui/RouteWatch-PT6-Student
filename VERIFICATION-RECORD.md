# RouteWatch — Test and Verification Record

**Course:** ITSD81 — Desktop Application Development  
**Activity:** Performance Task 6: RouteWatch — Software Verification, Stabilization & Deployment  
**Team Members:** [Member 1 Name], [Member 2 Name]  
**Date:** November 30, 2026  

---

## 1. Automated Test Suite (`TC-01` through `TC-08`)

* **Test Framework & Runner:** xUnit (`RouteWatch.Tests`), executed via Visual Studio Test Explorer / `dotnet test RouteWatch.sln`
* **Test Isolation:** Uses fake HTTP responses and temporary SQLite databases without requiring a continuous live external server
* **Latest Run Summary:** 9/9 tests passed (`ExampleHttpHandlerTest` and `ShipmentTests` `TC01`–`TC08`), 0 errors, 0 warnings

| Test ID | Test Case Name | Status | Notes / Scope Verified |
| :--- | :--- | :--- | :--- |
| TC-01 | Valid API Response Processing | Passed | Requests selected branch, stores shipment fields/timestamps, rejects mismatched branch response without altering data |
| TC-02 | HTTP Failure Preservation | Passed | Reports failure on unsuccessful HTTP response and preserves existing persisted records |
| TC-03 | Invalid JSON Recovery | Passed | Reports invalid data on malformed JSON response and leaves stored records unchanged |
| TC-04 | Idempotent Synchronization | Passed | Prevents duplicates on repeated sync, updates existing tracking records, retains omitted items, and keeps data on empty responses |
| TC-05 | Branch Isolation | Passed | Keeps records, queries, filters, and summaries isolated per branch (including shared tracking numbers across branches) |
| TC-06 | Filtering and Summary Accuracy | Passed | Filters displayed shipments by status while keeping branch summary counts based on the full branch dataset; `All` restores full list |
| TC-07 | CSV Export Correctness | Passed | Exports displayed rows with required columns and properly escaped commas, quotes, and special characters |
| TC-08 | Persistence Across Application Sessions | Passed | Persists records in a file-backed SQLite database across context/service disposal and reopening |

---

## 2. Manual Acceptance Checks (`MA-01` and `MA-02`)

### MA-01 — Responsive External Operations
* **Delayed Service Check:** Started the local HubLink service (`http://127.0.0.1:5080`), checked **Use delay test (MA-01)**, triggered **Refresh from service**, and interacted with the UI while waiting. Confirmed the window stayed responsive, prevented overlapping refreshes, updated the status banner upon completion, and unchecked **Use delay test (MA-01)** afterward.
* **Unavailable Service Check:** With **Use delay test (MA-01)** unchecked and the local HubLink service stopped, triggered **Refresh from service**. Confirmed the app reported a retrieval failure and kept previously saved local records visible without presenting them as newly retrieved.

### MA-02 — Self-Contained Application Release
* **Publish & Standalone Launch:** Published a self-contained Windows x64 build (`win-x64`) and launched `RouteWatch.Desktop.exe` outside Visual Studio.
* **Package & Local Workflow Check:** Verified `appsettings.json`, native SQLite files (`e_sqlite3.dll`, `SQLitePCLRaw.provider.e_sqlite3.dll`), and bundled runtime dependencies were present in the publish folder, and verified local record browsing, status filtering, and CSV export.

---

## 3. Incomplete Checks, Limitations & Notes

* **Cross-machine runtime test:** [State whether you tested the `win-x64` build on a separate Windows x64 machine without a .NET SDK/runtime installed, or note if only local machine verification was performed.]
* **Additional edge cases:** [Optional: note any additional edge cases or warnings observed, such as NuGet vulnerability warnings during build.]