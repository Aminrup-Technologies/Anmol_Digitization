# ITSM Phase 1B – Complete UAT Defect Register (appsuat)

**Date:** 04 December 2026  
**Environment:** `appsuat.anmolindustries.com` (IIS `qaqcuat` / `MUMANMOAPP01`)  
**Charter:** Test/report only — no source, SQL, config ACL, deploy, or Git changes  
**Build:** Live DLL SHA-256 `25EF438CD602F8C5A69115F8FA2CDEDD67EAAC94AA1586AECA9081435E4B509A` (charter-verified)

## appsuat defects

| Defect ID | Severity | Area | Summary | Status | Evidence |
|---|---|---|---|---|---|
| DEF-P1B-002 | High | R4 / R6 | Sales East claim/group-assignment positive path still lacks a verified Sales East support-group fixture (e.g. Network Manage with eligible TL/member). Corp East path succeeded via auto-assign to AHO523 (Local UAT Gap R6 Group TL). Do not treat AHO085 Corporate East as a Sales East positive. | Open on appsuat | SupportGroupConfig shows only Corp East group; R6 claim matrix not completed |

### Additive note — 04-Dec-2026 ~08:31 IST (do not close DEF-P1B-002)

- **AHO537 = Corp East requester** (not Support Group agent). Membership absence in Local UAT Gap R6 Group is expected.
- Corp East **positive claim PASS**: IR26120010 requested by AHO537; claimed by AHO523 (TL). Evidence `appsuat-r6-ir26120010-aho523-claimed.png`.
- Same-group reassignment to a **peer** remains **BLOCKED** (group has only AHO523).
- Sales East **negative claim isolation PASS** for Corp East agent AHO523 on IR26120011 (detail visible; Take ownership absent). Evidence `appsuat-r6-aho523-saleseast-ir26120011-no-takeownership.png`.
- **DEF-P1B-002 stays Open** until a legitimate Sales East support-group positive claim/assign path is evidenced. Corp East claim + Sales East deny do **not** close it.

### Additive note — 04-Dec-2026 ~08:45 IST — Pan India Infra Team config attempt

- Created inactive Corporate East shell **Pan India Infra Team** with member AHO085 only.
- UI cannot express PAN India / multi-branch group scope; membership is same-branch only.
- Required TL B0704 (Corporate North) and members B0718 / S522 fail Corporate East eligibility — membership stopped without master-data changes.
- Infrastructure taxonomy mappings not configured; no catalog parent named “Infrastructure”.
- Does **not** close DEF-P1B-002. See `appsuat-r6-pan-india-infra-group-configuration.md`.
| DEF-P1B-A01 | Low | R7 evidence | Approval pause/resume and response-clock numeric reconciliation incomplete — lifecycle transitions observed, but remaining-hours math vs audit not fully evidenced. | Open (evidence gap) | SR26120007 / IR26120008 sessions |

## Closed / not reproduced on appsuat

| Defect ID | Prior (ailqaqc) | appsuat disposition |
|---|---|---|
| DEF-P1B-001 | Open — IIS 403 on `*Config.aspx` | **Not reproduced.** Category/Approval/Sla/SupportGroup Config all HTTP **200** for AHO445. Treat as **environment-specific ailqaqc issue**; do not carry as appsuat open defect. |
| DEF-P1B-003 | Open — SR Manager positive blocked | **Closed on appsuat.** Manager **AHO450 Ram Kumar Sinha** found via Switch User search; approved SR26120007 (partial), then AHO540 final approve. |
| DEF-P1B-004 | Transient EF mismatch | **Not reproduced** on executed appsuat paths. |

## Historical ailqaqc note

Prior host evidence remains in `itsm_phase1b_uat_defect_register_2026_12_03.md`. appsuat results supersede for this environment only.

## Correction path

Any code/hosting fix requires a separately authorised change cycle. This UAT pack does not implement fixes.
