# Appsuat UAT Gate — Release Checklist

| Field | Value |
| --- | --- |
| Gate status | **BLOCKED** (not GO) |
| Depends on | Owner OD-02 selection in `ARTIFACT-APPROVAL-RECORD.md` |
| Prior blocked pack | `evidence-e2e-uat-20261204-153412/` |

## Exact evidence required to release the appsuat UAT gate

Complete in order. Each row needs observed evidence in a **new** dated pack (not this authorization pack).

| # | Check | Pass criterion | Evidence artifact | Done |
| --- | --- | --- | --- | --- |
| 1 | Owner-selected SHA | Written approval of **one** exact SHA (C1 / C2 / C4) | Signed `ARTIFACT-APPROVAL-RECORD` or owner email/ticket quote | ☐ |
| 2 | OD-02 deploy authorization | Explicit authorize appsuat IIS `AnmolDristi.dll` replace only; Production excluded | Change ticket | ☐ |
| 3 | Deploy executed | Authorized operator completes replace | Ops record / timestamp | ☐ |
| 4 | Live hash proof | SHA of **live** appsuat bin equals approved SHA | Hash file + path of live DLL | ☐ |
| 5 | Initializer remediation smoke | Appsuat CreateTicket loads **without** ItsmDbContext model-compatibility exception | Screenshot + URL | ☐ |
| 6 | DB identity | Appsuat uses authorized UAT DB (`AnmolDristiDev` or named equivalent); Co 1094 scope confirmed | Conn evidence without secret values | ☐ |
| 7 | Controlled credentials | IR/SR matrix accounts available | Owner list (no passwords in git) | ☐ |
| 8 | Formal E2E authorization | Separate owner authorize to run appsuat IR/SR E2E pack | Ticket / statement | ☐ |

**Gate release rule:** Rows **1–5** must be PASS before any formal appsuat IR/SR E2E execution. Rows 6–7 required before create/mutate tickets. This pack does **not** mark the gate GO.

## Hard stops

- Unknown or `6D91AA3F…` live hash.
- Deploying without exact SHA match to owner selection.
- Claiming remediation from localhost PASS alone.
- EF migrations, fabricated `__MigrationHistory`, SQL writes, or mapping changes as “deploy helpers”.
- Production touch.

## Remaining Phase E closure criteria (after appsuat gate)

See `OWNER-DECISION-REGISTER.md`. Phase E remains open until at least:

1. Appsuat formal E2E pack executed under approved SHA (post-gate).
2. OD-04 HOD / company-default disposition (execute or defer with written scope).
3. OD-05 precedence Option A or B recorded (and A executed if chosen).
4. OD-06 Option A, B, or C recorded (and A/B executed if chosen).
5. Explicit owner statement that Phase E is closed — **not** inferred.

**This pack does not close Phase E.**
