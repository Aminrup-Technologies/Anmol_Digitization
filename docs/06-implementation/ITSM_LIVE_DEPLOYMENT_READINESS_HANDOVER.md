# ITSM — Live Deployment Check and Readiness Handover

**Handover date:** 2026-12-09  
**From:** Phase 1B controlled UAT execution cycle (closed at evidence position)  
**To:** Live Deployment Check and Readiness review  
**UAT closure reference:** `docs/06-implementation/ITSM_PHASE1B_UAT_CLOSURE_ASSESSMENT.md`  

**This document is a checklist for the next phase. It is not an approval, not a Go-Live certificate, and not Phase 1B acceptance.**

---

## 1. Incoming UAT position (summary)

| Item | Position |
|---|---|
| Branch (verified at UAT cutoff) | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD (verified) | `de8de545571e9fee990ce987ce51723b2514adfc` |
| Gate 1 | ACCEPT WITH CONDITIONS (agent-eligibility); not Go-Live |
| Master register | 50 PASS / 5 PARTIAL / 8 BLOCKED / 19 NOT TESTED / 0 FAIL |
| Batch A evidence | R10-04/05, AUTH-06 PASS in evidence; AUTH1-03/SEC-01 BLOCKED; AUTH-04 not started — register not yet updated |
| Batch B | Preflight only; hold/resolve chain not executed |
| Fixture note | SR26120029 remains Pending Approval (Batch A) — do not alter unless newly authorized |

Carry residual UAT risks into every Go-Live gate below.

---

## 2. Next review areas (checklist)

### 2.1 Release commit and source integrity

- [ ] Confirm the intended production release commit / tag (do not assume HEAD = ship).  
- [ ] Confirm Gate 1 commit `6d764b7…` relationship to the release candidate.  
- [ ] Inventory dirty/untracked local files; exclude non-release content from the package.  
- [ ] Confirm no unintended Web.config / secret / environment retargeting in the release set.  
- [ ] Record SHA256 (or equivalent) of the build outputs used for Live.

### 2.2 Build reproducibility and deployment package verification

- [ ] Clean rebuild from the approved commit via MSBuild against `AnmolDristi.sln`.  
- [ ] Compare package contents to UAT-proven DLL set where applicable.  
- [ ] Store deployment package artefact and checksum in the release evidence folder.  
- [ ] Confirm no bundler/npm/Python build steps were introduced contrary to repo norms.

### 2.3 Database schema and migration readiness

- [ ] Diff Live schema vs required ITSM objects (read-only first).  
- [ ] List pending migrations / T-SQL packages and owner approval for each.  
- [ ] Confirm **no** unauthorized schema change during readiness.  
- [ ] Backup / restore drill and rollback scripts identified before apply.  
- [ ] Note: AGENTS.md — workflow Status and `FinalApprovedAmount` ownership remain SP-side; do not invent C# Status patches.

### 2.4 Production configuration and secrets

- [ ] Production `Web.config` / connection strings treated as security boundary (do not commit secrets).  
- [ ] Environment target confirmed (Live vs UAT).  
- [ ] Feature flags / ITSM settings reviewed.  
- [ ] File share / attachment paths validated.

### 2.5 Authentication, authorization and tenant isolation

- [ ] RoleKey `ITSM_Agent` eligibility behaviour confirmed on Live after deploy (smoke).  
- [ ] Switch User / Admin boundaries re-checked in smoke (non-destructive).  
- [ ] Tenant `CompanyId` isolation plan (UAT lacked other-company tickets — SEC-01 residual).  
- [ ] AUTH1-03 / AUTH-04 residuals tracked as known gaps or deferred Live risks.

### 2.6 Notification configuration and sender activation

- [ ] Mail / notification sender enabled or explicitly waived for Live.  
- [ ] Approval / assignment notification paths smoke-tested with non-prod recipients first if required.  
- [ ] Failure handling and retry ownership documented.

### 2.7 IIS deployment procedure and rollback

- [ ] IIS site / app pool / bindings documented for Live.  
- [ ] Deployment steps (stop, backup, deploy, start) written and owned.  
- [ ] Rollback package and procedure rehearsed or signed.  
- [ ] Post-deploy smoke owner named.

### 2.8 Production smoke-test plan

Minimum post-deploy smoke (adapt to Live policy):

- [ ] Login / session.  
- [ ] Ticket List / Create (non-destructive or disposable Live UAT policy).  
- [ ] Eligible agent assign / My Queue.  
- [ ] Ineligible assign denied.  
- [ ] Approval path smoke if authorized.  
- [ ] No yellow-screen / critical exceptions.

Do **not** treat residual NOT TESTED Phase 1B cases as covered by smoke alone.

### 2.9 Monitoring, backup and operational ownership

- [ ] IIS / app logging access confirmed (UAT SMK-07 was BLOCKED from Cursor).  
- [ ] Backup schedule and RPO/RTO for Live DB.  
- [ ] On-call / ITSM ops owner named.  
- [ ] Defect triage path for post-Go-Live.

### 2.10 Formal Go-Live approval

- [ ] UAT closure assessment reviewed by owner.  
- [ ] Outstanding BLOCKED/PARTIAL/NOT TESTED risk accepted or mitigated.  
- [ ] Register hygiene (Batch A / Gate 1 / Dec 8) disposition recorded.  
- [ ] R6-05 / DEF-P1B-002 / R6-09 / Pan India decisions dispositioned or explicitly deferred with risk acceptance.  
- [ ] Signed Go-Live approval (date, name, environment) — **separate artefact**; not this file.

---

## 3. Suggested evidence folder for the next phase

Create only when Live readiness work is authorized, e.g.:

`docs/06-implementation/evidence-live-readiness-YYYYMMDD/`

Do not fabricate PASS/signatures/dates.

---

## 4. Explicit non-claims

| Claim | Status |
|---|---|
| Phase 1B complete | **Not claimed** |
| Production ready | **Not claimed** |
| Go-Live approved | **Not claimed** |
| Master register fully reconciled | **Not claimed** |

---

*End of Live Deployment Readiness handover checklist.*
