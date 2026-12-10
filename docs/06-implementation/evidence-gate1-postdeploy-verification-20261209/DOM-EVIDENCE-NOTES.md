# Gate 1 Post-Deployment — DOM / Session Evidence Notes

**Environment:** `https://appsuat.anmolindustries.com`  
**Session window (IST):** 2026-12-09 approximately 00:44–00:50  
**Evidence class:** Cursor live application testing (browser DOM / accessibility tree / Runtime.evaluate text extracts).  
**Not:** deployment-operator binary hash; server log inspection; database mutation.

PNG capture after ~00:46 IST was blocked because the Cursor browser window was hidden/minimized. Early PNGs were retained under `screenshots/`. Later checks rely on these DOM notes.

## Observed session facts

| Time (approx IST) | Identity | Observation |
|---|---|---|
| 00:45 | AHO445 | `home.aspx` — Employee Code AHO445; Welcome Back |
| 00:45 | AHO445 | `TicketList.aspx` My Queue — **2 ticket(s)** IR26120016, IR26120028 |
| 00:45–00:46 | AHO445 | `TicketDetail.aspx?id=105` IR26120016 — New / P1; Assignee Kaushik Kumar Majhi; Audit Trail present |
| 00:46–00:47 | AHO445 | All Open — **111 ticket(s)**; includes SR26120028, SR26120025 |
| 00:47 | AHO445 | Status filter Pending Approval + Search — **16 ticket(s)** |
| 00:47 | AHO445 → AHO539 | Switch User search AHO539 → Ayushi Jaiswal Active; impersonation banner confirmed |
| 00:47 | AHO539 | My Queue — **1 ticket(s)** SR26120022; detail `id=120` Resolved / P2; Audit present |
| 00:47 | AHO539 | All Open — **111 ticket(s)** |
| 00:47 | AHO445 | Unauthorized Switch User search `ZZZ99999` → **No active employees found** |
| 00:48 | AHO445 → AHO523 | Switch User → Dinabandhu Adhikary; My Queue **29 ticket(s)**; page 2 showed IR26120007… |
| 00:48 | AHO445 → AHO450 | Ram Kumar Sinha; My Queue **0 ticket(s)**; All Open tab still visible |
| 00:48–00:49 | AHO445 → AHS1312 | Pralay Kumar Bhowmick; could open IR26120016 detail (queue-scoped viewer) |
| 00:49 | AHO445 | SR26120025 `id=133` In Progress; Assignee Nabarun Basu; Audit includes AHO489→AHO456 reassignment |
| 00:49 | AHO445 | IR26120029 `id=136` Resolved; Assignee Ajay Kumar; Storage/NAS |

## Explicit non-claims in these notes

- Does not prove AppSuat DLL SHA (deployment-operator evidence only).
- Does not prove server-side Switch User authorization beyond normal UI search behaviour.
- Does not claim IIS / Event Viewer cleanliness (logs not accessible from Cursor).
