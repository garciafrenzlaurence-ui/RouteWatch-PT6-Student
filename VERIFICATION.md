# Verification Checklist

Method: manual testing on Windows against the instructor-provided local API on port 5081.
"Temporary screen" means an earlier test UI that showed only the inputs, Refresh, status message and summary counts.

Status: Verified / Partial (recheck needed) / Not verified

| ID | Scenario | How checked | Status |
|---|---|---|---|
| AC-01 | Retrieve and display shipments | Loaded BR-001 in the final UI; five shipments displayed. | Verified |
| AC-02 | Status filters | Final UI: All, Pending, Delivered and Exception lists checked. InTransit checked only through its CSV export (HUB-1001, HUB-1005). | Partial |
| AC-03 | Operational summary | BR-001: Total 5, Pending 1, InTransit 2, Delivered 1, Exception 1; unchanged in the filter views checked. | Verified |
| AC-04 | Responsive refresh | Temporary screen: loading message shown and Refresh disabled. Responsiveness and display of a changed response not yet confirmed. | Partial |
| AC-05 | Failures and retry | Temporary screen: HTTP 400, HTTP 500, delay timeout, stopped server, and successful retry after restart. Not yet repeated in the final UI. | Partial |
| AC-06 | Empty and invalid responses | Temporary screen: BR-999 shown as empty; invalid JSON showed an error. Not yet repeated in the final UI. | Partial |
| AC-07 | Filtered CSV export | Filtered exports were checked before the columns were corrected. Retest required with the five required columns. | Not verified |
| AC-08 | Export that cannot be completed | Not yet tested. | Not verified |