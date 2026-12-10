# ITSM notification URL remediation — evidence for independent review

| Field | Value |
| --- | --- |
| Prepared | 2026-12-08 |
| Updated | 2026-12-08 (production RC scope: UAT + LIVE only) |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| Scope | Notification public-origin remediation; UAT/LIVE transforms and FileSystem publish profiles; NotificationTests |
| Mode | Scoped commit authorized by owner for release candidate preparation — no production deploy, no sender activation, no DB mutation |
| FreeBuff role | Independent review of this change set before any deployment decision |

This file is an **execution / evidence record**. It invents no approval and
**does not authorize deployment**.

Companion developer note:
[`docs/06-implementation/technical-guidelines.md`](../technical-guidelines.md) §5.3.

---

## 1. Defect and remediation (approved business behaviour)

| Item | Fact |
| --- | --- |
| Observed defect | Appsuat ITSM notices linked to `https://apps.anmolindustries.com` |
| Cause | Missing `ItsmPublicBaseUrl` fell through to `VmsPublicBaseUrl`; Release sets that key to the LIVE host |
| Remediation | ITSM reads **only** `ItsmPublicBaseUrl`; invalid or missing → fail closed (no queue row); environment transforms set the key |
| No VMS fallback | Restored nowhere; `ItsmNotification` does not read `VmsPublicBaseUrl` |

Owner decisions applied:

1. Keep UAT `VmsPublicBaseUrl` transform unchanged.
2. Standardize on `UAT.pubxml` + `Web.UAT.config` and `LIVE.pubxml` + `Web.LIVE.config`.
3. **Exclude** Development transform/profile from this production RC commit (local-only if present).

---

## 2. Environment origins in this RC

| Environment | Profile / transform | `ItsmPublicBaseUrl` | In this RC commit? |
| --- | --- | --- | --- |
| UAT | `UAT.pubxml` → `Web.Release.config` then `Web.UAT.config` | `https://appsuat.anmolindustries.com` | **Yes** |
| LIVE | `LIVE.pubxml` → `Web.Release.config` then `Web.LIVE.config` | `https://apps.anmolindustries.com` | **Yes** |
| Generic Release / LocalDeploy | `Web.Release.config` removes the key | absent → fail closed | **Yes** (Release transform) |

---

## 3. FreeBuff condition corrections (retained)

| # | Condition | Status |
| --- | --- | --- |
| 1 | UAT/LIVE outputs outside LocalDeploy deletion root | **Addressed** — `D:\DeployPackages-UAT`, `D:\DeployPackages-LIVE` |
| 2 | P-5 mutual ancestor checks + P-5N negative test | **Addressed** |
| 3 | Debug/local notification limitation documented | **Addressed** — §5.3 |
| 4 | This evidence record | **Addressed** (RC-scoped) |

---

## 4. Files in the scoped RC

| Item | Role |
| --- | --- |
| `ItsmNotification.cs` / `ItsmNotificationUrlRules.cs` | Itsm-only origin; fail closed |
| `TicketService.cs` | Skip created-notice when origin null |
| `Web.Release.config` / `Web.UAT.config` / `Web.LIVE.config` | Transforms |
| `UAT.pubxml` / `LIVE.pubxml` | FileSystem publish outside LocalDeploy root |
| `AnmolDristi.csproj` / `AssemblyInfo.cs` | Registration + InternalsVisibleTo tests |
| `tests/ITSM.NotificationTests/` | Unit/config/transform coverage for this RC |

**Explicitly out of RC:** `ClaimAuditorRouting.cs`, login/SwitchUser/SalesMonthlyReview dirties, `Web.config`, catalog migrations, TA/DA SQL, Development profile/transform, unrelated evidence trees.

---

## 5. Publish-directory safety

| Profile | Output / method | Under LocalDeploy (`D:\DeployPackages`)? |
| --- | --- | --- |
| `LocalDeploy.pubxml` | `D:\DeployPackages` | Deletion root |
| `UAT.pubxml` | `D:\DeployPackages-UAT` | No |
| `LIVE.pubxml` | `D:\DeployPackages-LIVE` | No |

---

## 6. Disposition

| Item | Disposition |
| --- | --- |
| UAT / LIVE remediation in scoped RC | Authorized for commit + clean package build |
| Production deployment / sender activation | **Not claimed** |
| Development host profile | **Out of this RC** |
