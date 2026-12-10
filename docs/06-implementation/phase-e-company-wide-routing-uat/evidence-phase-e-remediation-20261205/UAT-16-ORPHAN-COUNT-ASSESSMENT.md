# UAT-16 — Orphan-Unassigned Count Evidence Reconciliation

| Field | Value |
|---|---|
| Prepared | 2026-12-05 |
| Mode | Read-only reconciliation of **existing** repository artifacts |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `c61f1e867331678d4f12b7831d06cd7bfa526064` |
| Formal checklist | `…/evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/TESTER-CHECKLIST-IR-SR.md` (UAT-16) |
| Stage 2A after-count record | `…/evidence-phase-e-appsuat-uat-session-20261205-043851/UAT-16-orphan-after-count.md` |
| SQL / database access this assessment | **None** — no connect, no query, no Appsuat actions |

Previously reported headline: baseline **32**, after **32**, difference **0**.  
This file does **not** treat that as a **verified** zero-change result. See §5–§7.

---

## 1. Executive result

**UAT-16 remains PARTIAL.**

A formal prep baseline of **32** orphan-unassigned tickets is retained in-repository with server/database identity and a UAT reader principal. An after-count of **32** is **documented from conversation** under the same server/database names and an explicit `CompanyId = 1094` predicate, but **no** SQL execution log, MCP transcript, or database-generated result set is retained for that after-count.

Additionally:

1. The after-count SQL principal is reported as **`sa` / `dbo`** (privileged). It is **not** a least-privilege or dedicated read-only identity. Owner acceptance of that exception remains **pending** (checklist / Stage 2A).
2. Baseline and after-count **predicates are not text-identical** in retained evidence (blank-assignee handling and explicit `CompanyId` filter).
3. Baseline and after-count used **different** reported SQL principals (`user-AnmolDristi-UAT-Reader` vs `sa`/`dbo`).
4. Historical `SupportGroupId = 1` spot-check was **not** re-executed at after-count.

Do **not** mark UAT-16 unconditional **PASS** until §8 gaps are closed or the owner formally accepts the PARTIAL/qualified scope.

---

## 2. Evidence inventory

| Artifact | Role | Retained? |
|---|---|---|
| `…191813/uat-db-baseline-snapshot.md` | Formal pre-UAT orphan count **32**; server/DB; reader MCP | **Yes** |
| `…191813/FORMAL-IR-SR-UAT-PREPARATION-REPORT.md` | Prep summary; orphan **32**; all tickets CompanyId 1094 | **Yes** |
| `…191813/TESTER-CHECKLIST-IR-SR.md` §UAT-16 | Expected remain **32**; Actual quotes after-count + `sa`/`dbo` | **Yes** |
| `…043851/UAT-16-orphan-after-count.md` | Stage 2A record of conversation after-count | **Yes** (documentation of conversation — **not** a SQL log) |
| `…043851/FREEBUFF-REVIEW-EVIDENCE-INDEX.md` | Lists UAT-16 as PASS w/ privileged-identity qualification; notes **no** SQL log | **Yes** |
| `…042724/EVIDENCE-TO-TESTCASE-TRACEABILITY.md` | Traceability: after-count conversation-only; owner exception pending | **Yes** |
| `…153412/UAT-DB-VERIFICATION.md` | Earlier retained SQL text: `AssigneeCode IS NULL AND SupportGroupId IS NULL` → 32 | **Yes** (prior Phase E pack; not the formal UAT-16 after-count) |
| `…153930/AUDIT-DB-VERIFICATION.md` | Prior orphan COUNT prose (IS NULL only) → 32 | **Yes** (prior pack) |
| Dedicated `.sql` script for formal baseline or after-count | Exact executable script filed for UAT-16 pair | **No** located under Phase E UAT trees |
| After-count query result grid / MCP export / SQL Server audit | Machine-retained after-count output | **Not located** |
| FreeBuff independent UAT-16 review artifact beyond index notes | Dedicated FreeBuff PASS file for orphan count | **Not located** (index warns conversation FreeBuff claims are insufficient) |

---

## 3. Baseline versus after-count comparison matrix

| Dimension | Formal baseline (`uat-db-baseline-snapshot.md`) | After-count (`UAT-16-orphan-after-count.md` + checklist) | Comparable? |
|---|---|---|---|
| Server | `MUMANMOAPP01\SQLEXPRESS` (`@@SERVERNAME`) | `MUMANMOAPP01\SQLEXPRESS` (reported) | **Yes** (same names) |
| Database | `AnmolDristiDev` (`DB_NAME()`) | `AnmolDristiDev` (reported) | **Yes** (same names) |
| Capture / execution time | **2026-12-04 ~19:18 IST** | Session window **2026-12-05 ~04:41–10:32 IST**; exact after-count clock time **not** retained beyond Stage 2A doc date | **Partial** — same env claimed; after timestamp imprecise |
| CompanyId scope | Orphan metric prose **omits** `CompanyId = 1094`; separate section: tickets **1094 only**, Other **0** | Explicit `AND CompanyId = 1094` | **Ambiguous** — numerically likely equivalent *if* Other still 0; **not** proven identical by shared SQL text |
| Assignee predicate | Prose: `AssigneeCode` **null/blank** | `(AssigneeCode IS NULL OR LTRIM(RTRIM(AssigneeCode)) = '')` | **Likely aligned in intent**; baseline exact SQL **not** retained in formal pack |
| SupportGroupId predicate | `SupportGroupId IS NULL` | `SupportGroupId IS NULL` | **Yes** |
| Additional filters | None stated on orphan metric | None beyond CompanyId | See CompanyId row |
| SQL principal | `user-AnmolDristi-UAT-Reader` (**SELECT only**) | **`sa` / `dbo`** (privileged); operational label `ANMOLDRISTI_UAT_SQL_USER` | **No** — principals differ |
| Operation | Read-only SELECT (prep) | SELECT only (**reported**); no schema/data changes reported | Claimed same class; after not independently logged |
| Retained output | Snapshot markdown with count **32** | Conversation result recorded as **32**; **no** query log artifact | **Weaker** after-count integrity |
| Count | **32** | **32** (reported) | Numbers match; verification incomplete |
| Difference | — | Reported **0** | **Not verified** as zero-change under identical retained predicates/principals |

---

## 4. Exact predicate comparison

### 4.1 Formal baseline (retained prose — no dedicated `.sql` in that pack)

From `uat-db-baseline-snapshot.md`:

> Count (`AssigneeCode` null/blank AND `SupportGroupId` IS NULL) = **32**

CompanyId is **not** written into that count formula. Tenant section separately states CompanyId **1094** ticket count **97**, Other **0**.

### 4.2 Closest earlier retained SQL (prior pack — context only)

From `evidence-e2e-uat-20261204-153412/UAT-DB-VERIFICATION.md`:

```sql
SELECT COUNT_BIG(1) AS OrphanUnassignedCount
FROM AnmolDristiDev.itsm.Tickets
WHERE AssigneeCode IS NULL AND SupportGroupId IS NULL;
```

Notes vs formal UAT-16 after-count:

- Uses **`AssigneeCode IS NULL` only** (no `LTRIM` blank branch).
- **No** `CompanyId = 1094`.
- Result **32** under UAT reader MCP.

This is **not** the formal after-count artifact; it shows historical Phase E practice before the conversation-reported predicate.

### 4.3 After-count (conversation-reported SQL text)

From `UAT-16-orphan-after-count.md`:

```sql
SELECT COUNT_BIG(1) AS OrphanUnassignedCount
FROM AnmolDristiDev.itsm.Tickets
WHERE (AssigneeCode IS NULL OR LTRIM(RTRIM(AssigneeCode)) = '')
  AND SupportGroupId IS NULL
  AND CompanyId = 1094
```

### 4.4 Predicate reconciliation finding

| Element | Baseline formal | After-count reported | Match? |
|---|---|---|---|
| `SupportGroupId IS NULL` | Yes | Yes | **Match** |
| Null assignee | Yes | Yes | **Match** |
| Blank assignee (`LTRIM`/`RTRIM`) | Stated as “blank” in prose; SQL not filed | Explicit `LTRIM(RTRIM(...)) = ''` | **Intentional match claimed; SQL not dual-retained** |
| `CompanyId = 1094` | Not in orphan formula; DB said Other=0 | Explicit filter | **Not text-identical** |
| Schema/object | Implied `itsm.Tickets` | `AnmolDristiDev.itsm.Tickets` | Compatible |

**Conclusion:** Predicates are **related** but **not proven identical** from dual retained executable SQL. CompanyId and blank-string handling prevent calling baseline and after-count a rigorously matched pair without owner acceptance of equivalence **or** a re-run with one shared script.

---

## 5. Principal and database comparison

| Item | Baseline | After-count |
|---|---|---|
| Database | `AnmolDristiDev` | `AnmolDristiDev` |
| Server | `MUMANMOAPP01\SQLEXPRESS` | `MUMANMOAPP01\SQLEXPRESS` |
| Principal | MCP **`user-AnmolDristi-UAT-Reader`** (SELECT only) | **`sa` / `dbo`** |
| Operational label | Reader MCP name | `ANMOLDRISTI_UAT_SQL_USER` |
| Least-privilege read-only? | Reader described as SELECT-only | **No** — privileged `sa`/`dbo` |
| Owner acceptance of after-count principal | n/a (reader) | **Pending** |

**Disclosure (required):** The previously reported after-count execution principal is **`sa` / `dbo`**. This assessment does **not** describe that session as least-privilege or as a dedicated read-only SQL identity.

---

## 6. Count reconciliation

| Metric | Value in retained docs | Integrity |
|---|---|---|
| Baseline count | **32** | Snapshot + prep report in-repo |
| After-count | **32** | Conversation → Stage 2A markdown only |
| Reported difference | **0** | Arithmetic on reported numbers only |
| Verified zero-change? | **No** | Predicate/principal/output gaps (§3–§5) |
| Historical Group 1 spot-check at after-count | **Not re-executed** | Checklist / Stage 2A |

Interpretation allowed by evidence:

- It is fair to say Phase E documentation **reports** orphan-unassigned **32 before and 32 after**.
- It is **not** fair to certify a **verified** preservation result (identical predicate, tenant scope, principal class, and retained outputs) from the repository alone.

---

## 7. Missing evidence and limitations

### Missing

1. Retained after-count **SQL log / MCP transcript / result grid**.
2. Formal baseline **executable SQL** text matching the after-count script (or a single shared script used both times).
3. Owner acceptance of the **`sa`/`dbo`** privileged-identity exception.
4. After-count re-spot-check of historical `SupportGroupId = 1` tickets listed in the baseline snapshot.
5. Exact after-count **timestamp** and tool path (SSMS / MCP / other) beyond session window prose.
6. Independent FreeBuff UAT-16 review file (index notes conversation FreeBuff claims are insufficient).

### Limitations of this assessment

- No database was queried; counts were **not** re-observed here.
- Equivalence of CompanyId-filtered vs unfiltered orphan counts depends on “Other = 0” remaining true at after-count — asserted historically at baseline, **not** re-proven in after-count docs beyond the filter itself.
- Stage 1 checklist disposition (“PASS — count 32; privileged identity qualification”) is a **quoted prior disposition**, not re-certified by this reconciliation.

---

## 8. Minimum action to close gaps

Pick **one** closure track:

**Track A — Accept qualified PARTIAL → owner PASS (documentation)**

1. Owner written acceptance that conversation-reported after-count **32** under `sa`/`dbo` is acceptable Phase E evidence **despite** missing SQL log and principal mismatch with the UAT reader baseline.
2. Owner explicitly accepts predicate equivalence: baseline “null/blank + SupportGroupId IS NULL” (with baseline Other=0) ≡ after-count script with `LTRIM` blank + `CompanyId = 1094`.
3. Record that Group 1 spot-check remains waived or schedule it separately.

Without (1)–(2), keep **PARTIAL**.

**Track B — Re-verify under comparable conditions (strongest)**

1. Authorize a **SELECT-only** re-count (prefer `user-AnmolDristi-UAT-Reader` or another named least-privilege reader — **not** `sa` unless owner re-accepts privilege).
2. Run **one** shared predicate (recommend the after-count script including blank assignee + `CompanyId = 1094`) and retain the result artifact in-repo.
3. Optionally run the prior `AssigneeCode IS NULL`-only script and note any delta.
4. Re-list baseline historical `SupportGroupId = 1` ticket numbers still present.
5. File server, `DB_NAME()`, principal, timestamp, and full result text.

Track B can support unconditional **PASS** if count remains **32** and privilege is acceptable.

---

## 9. Verdict

| Option | Status |
|---|---|
| **PASS** (unqualified verified zero-change) | **No** |
| **PARTIAL** | **Yes** — baseline **32** retained; after **32** conversation-documented; `sa`/`dbo` disclosed; predicate/principal/output gaps open; owner exception pending |
| **NOT TESTED** | **No** — after-count was reported; evidence is incomplete, not absent |

**UAT-16 remains PARTIAL.** Do not treat difference **0** as independently verified zero-change from repository evidence alone.
