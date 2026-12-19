# Code review record — commits b0843ba (2026-12-15) to c17ea70 (2026-12-19)

| Item | Value |
|---|---|
| Date recorded | 2026-12-19 |
| Branch | `Q3_Oct26_Dec26_AILWorks_AminrupSupport` |
| HEAD when verified | `b4ba5fb` (merge after `c17ea70`) |
| Method | Read-only. Diffs, `git blame`, and current source files were read. |
| Not done | No build, no SQL, no database connection, no browser run. `AnmolDristi/Web.config` was not read. |
| Status of every item | Open. This record approves no change and selects no rule. |

This record has two parts: a first read-only review (findings 1-11) and a
second pass that checked each finding against the code. Where the second pass
disagrees with the first, the correction is stated per finding. All statements
are from reading files and diffs, not from running anything. Items marked
**Owner decision** are recorded as pending, per `AGENTS.md` §3.6 and §7.

## Summary of verdicts

| # | Topic | Verdict |
|---|---|---|
| 1 | Reception View chart vs grid (No-Show) | Confirmed |
| 2 | Branch Security CC | First claim wrong; different risk found |
| 3 | First-visit login gate | Confirmed; commit attribution refined |
| 4 | First-visit DPDP consent not stored | Confirmed; gap is older than the commits |
| 5 | ITSM Impact/Urgency and Category edits | Confirmed, wider than first reported |
| 6 | ITSM mail resend | Confirmed |
| 7 | Internal-note visibility | Confirmed, with limits |
| 8 | VMS backflush | Confirmed, one more inconsistency |
| 9 | VMS combined To/CC/BCC | Confirmed (`Web.config` not read) |
| 10 | Idle logout and online status | Partly wrong |
| 11 | ITSM modal | Confirmed by reading; browser path unverified |

## 1. Reception View chart does not match the grid for No-Show (`2211533`)

- `AnmolDristi/VMS_ReceptionistLogs.aspx.cs` L226-229: the grid filters
  `src.CycleStatus = 'NoShow'`.
- `BindChart` (L310-329) has no `NoShow` branch. It falls to
  `ISNULL(v.VisitStatus,'') = @Status`. Its source rows are limited to rows with
  an In time (L281-300), so a No-Show visit gives an empty or wrong chart while
  the grid lists rows. The `@Status` parameter is also added for `NoShow` at L339.
- L318-325: `Checked-In` and `Checked-Out` add `AND 1 = 1`. `git blame` shows
  these lines come from `c13b908` (2026-08-29), not `2211533`. The comment at L309
  ("numbers match the grid exactly") is false for these filters too.

## 2. Branch Security CC (`d6ff6d2`)

**Correction to the first review.** The claim that Security CC is skipped when
the Host has no email is wrong.

- `VMS_Registration.aspx.cs` L338-342 replaces a blank `hostEmail` with a
  fallback address (`isFallbackEmail = true`) before the L363 check, so the
  block at L363 always runs. Section 14b (L506-575) is inside it and also runs.
  The fallback logic dates from `f7e5e629` (2026-08-06).

**Actual risk.** `d6ff6d2` removed the previous CC source,
`VMS_OfficeSettings.EscalationEmailList`, and replaced it with
`VmsBranchContactRepository.GetActiveSecurityEmails`.

- `GetActiveSecurityEmails` returns an empty list when `dbo.VMS_BranchContacts`
  does not exist (`IsTableDeployed`, L114-136; L201-216) or has no active
  SECURITY row with a valid email.
- `VMS_Registration` then queues no `VMS_REG_CC` row and shows no error.
- A branch that previously received CC through its escalation list gets none
  until the table is deployed and SECURITY contacts are entered.
- The table script is a separate `@Execute = 0` script and is not deployed by default.

## 3. First-visit login gate (`f088649`, `16cbe9b`)

- `UserAuthService.TakeItTeamFirstVisit` (L146-187) requires
  `EmployeeStatus = 'Active'`, `LastLoginDate IS NULL`, and an empty
  `PasswordHash`, but only for members of `itsm.MST_CompanyItTeamMember`.
- `UserAuthService.FindFirstLogin` (L108-139) checks that the typed password
  equals the employee code, that there is no hash+salt pair, and that there is
  no legacy `Password`. It does not check `LastLoginDate`. Its summary says
  "First visit only".
- Active status is enforced later in `login.aspx.cs` `BeginFirstLogin` (L160-166).
- A row with a hash but no salt is treated as "no hash" (L127-130).
- Attribution: the `FindFirstLogin` gate is from `f088649`. Commit `16cbe9b`
  changed only the hint text in `login.aspx` (L87), the manual source, and the
  UAT script `Database/Deployments/UAT_ClearNeverSignedInLegacyPassword_20261215.sql`.
- Identity proof on this path is Manager Code plus date of joining
  (`btnVerifyAndUpdate_Click`, L1319-1331). Mobile and Email are overwritten
  (L1339) before the OTP is sent to the new number (L1352-1358). That existing
  reset logic is reused for a wider group.
- No application code sets `PasswordHash = NULL` (searched). How many active,
  already-signed-in accounts could use this path depends on database data and
  was not measured.

**Owner decision (pending):** whether first-visit sign-in must also require
`LastLoginDate IS NULL`.

## 4. First-visit DPDP consent is not stored

- `login.aspx.cs` `btnVerifyAndUpdate_Click` (L1252) requires the DPDP checkbox
  and writes consent to a text log only (L1336-1337). Its update (L1339) sets
  only `Mobile` and `Email`.
- The unused `btnVerifyAndUpdate_Click_OLD` (L1482; update at L1518-1522) sets
  `DPDPConsentGiven` and `DPDPConsentDate`.
- `git blame` shows the Mobile/Email-only update dates from `2b9c7d4d`
  (2026-06-08). The first-visit commits did not create the gap; they send more
  users through it.
- `viewusers.aspx.cs` (L95-96) reads `DPDPConsentGiven` and `DPDPConsentDate`
  from `MST_UserMaster`, so users who finish first-visit setup show "not given".
- `AccountActionRequired.aspx.cs` L213 writes consent only when an administrator
  has requested re-consent (`edf2866`).

**Owner decision (pending):** whether first-visit setup must store consent.

## 5. ITSM Impact/Urgency and Category edits (`817d3ab`)

File: `AnmolDristi/ITSM/BLL/TicketUpdateService.cs`.

- `UpdateImpactUrgency` (L702-858) validates the new Impact and Urgency as
  active (L737, L744) and recalculates Priority through
  `PriorityCalculationService.CalculatePriorityId`. That method returns the
  matrix priority without an active check on the Priority row
  (`PriorityCalculationService.cs` L21-30). `OverridePriority` does check
  `p.IsActive` (L652).
- No SLA recalculation on a priority change. SLA clocks bind once, in
  `SlaClockService.BindClocksForNewTicket`, using PriorityId and the full
  Category path (L82-117). A Category change therefore leaves the original SLA
  policy in place as well. `OverridePriority` has the same gap, so this is an
  existing rule gap.
- `UpdateCategory` (L865-968) validates the path for the RequestType and changes
  Category only. The summary states that assignee and support group are left
  unchanged (L863). The ticket can stay routed to the old group or mapping.
- Neither edit sends a notification.

**Owner decision (pending):** re-dispatch rule and SLA effect on priority or
category change.

## 6. ITSM mail resend (`c858757`, `a6c37d5`, `8f3cc27`)

File: `AnmolDristi/ITSM/BLL/ItsmMailResend.cs`.

- `ResolveToken` (L564-585) tests `IsEmployeeCode` first. `IsEmployeeCode`
  (L714-730) accepts any 2-20 letters/digits string. A single word such as
  "Payal" is therefore looked up as a code and fails with "not an active
  employee". The UI placeholder `AHO001, Payal Gupta` (`TicketDetail.aspx`
  L2226) works only because of the space. The Find button partly works around it.
- `TryLoad` (L639-698) lets the assignee who can process, the requester, any
  addressed recipient, or any holder of the ticket-view permission resend a
  notice. `ActivePeople` (L699-712) allows any active employee of the company
  as a recipient.
- `Queue` (L336-435) writes one queue row per recipient, including BCC.
  `TicketDetailService.LoadMailLog` sets `MailLogShowsAll = true` (L449), so
  every viewer sees all rows. BCC recipients appear as normal rows in Ticket
  Detail. The hidden-copy rule holds only in the combined body.

**Owner decision (pending):** who may resend, and whether BCC rows may show in
Ticket Detail.

## 7. Internal-note visibility (`8afb2c6`)

- `TicketDetailService.cs` L339-348: internal notes are shown when the actor is
  not the requester and is the assignee, any approver (any approval row,
  including rejected), a mapped agent, or an active support-group member.
- Limits: mapped-agent status counts only while the ticket is unassigned
  (L301-310). Group membership counts only while the ticket is not terminal
  (L316-320).
- `8afb2c6` deleted a header comment that said a view-only pending approver must
  not see internal comments. This is a deliberate rule change.

**Owner decision (pending):** confirm the change is intended.

## 8. VMS backflush (`2211533`)

File: `AnmolDristi/DAL/VmsVisitorManagementRepository.cs`.

- Heal (L1130-1190): with exactly one day row the heal writes the parent In time
  to that row even if the day's `VisitDate` differs from the In date. Heal runs
  only when the parent is expired-open or already has `ActualOutTime`.
- A still-valid open parent with a parent-level In and no day In is not healed.
  The day policy (L1192-1197) marks a past day NoShow.
- Added in this pass: when that parent later expires, the heal needs a day in
  `Scheduled` state (L1143-1148, L1174). The day is already NoShow, so the heal
  misses. The parent can then close as Checked-Out (`attended` is true, L1207-1217)
  while its day stays NoShow.
- Repair scripts `Database/Deployments/VMS_BackflushRepair/A_` and `B_` ship with
  `@Execute = 0`. Expected counts are hardcoded to the LIVE snapshot: A has
  `R1=8, R2=4, R3=1` (L47-49); B has `R4=94, R5=35` (L52-53). Until an owner
  runs them, the old bad rows stay.
- The only caller of `BackflushExpiredOpenVisits` is `VMS_AdminPending.aspx.cs`
  (L86), a manual button. No scheduled job exists in `Database/`. The "nightly"
  label is not backed by a schedule here.

## 9. VMS combined To/CC/BCC (`d6ff6d2`, `f70ab9c`)

- `VmsNotifyCombinedMailEnabled` is read in `VmsAdminNotificationRepository.cs`
  (L316, L1481-1487). It is not set in `Web.Release.config`, `Web.LIVE.config`,
  `Web.UAT.config`, or `Web.Debug.config`. `Web.config` was not read, per
  `AGENTS.md` §3.4.
- No C# in this repository reads `CcEmails` or `BccEmails` for sending; they are
  written only (L1574-1591). The commit message says the external sender must
  read them first. If the flag is enabled early, copies are lost.
- The queue columns come from `Database/Deployments/NotificationQueue_CcBcc/`.
  `VMS_BranchContacts` is a separate `@Execute = 0` script, not deployed by default.

## 10. Idle logout and online status (`a6449ff`)

**Correction to the first review.** The claim that a failed logout redirect has
no retry is partly wrong.

- `Dristi.Master`: `idleLoggingOut = true` is set before logout (L192). If the
  redirect fails the idle path does not run again.
- `doLogout` (L370-402) removes `ActiveLoginToken`. The token check that runs
  every 60 seconds (`CHECK_INTERVAL_MS`, L294; `validateTokenPing`, L420-428)
  finds no token and calls `doLogout` again. The redirect is retried about every
  minute. The server logout call goes out once, with the token read before removal.
- `LogoutHandler.ashx.cs` was not changed by `a6449ff`. The commit changed only
  the idle path to call it.
- Still true: activity is tracked only on `mousemove` and `keypress`
  (L235-236). Click, scroll, and touch do not reset the timer.
- `viewusers.aspx.cs` uses a 3-minute online window (L18) against 30-second and
  60-second heartbeats in the master page. That is consistent.
- Older code, not in this range: `LogoutHandler.ashx` ends the session and clears
  server session state on any GET with a valid GUID, and returns the exception
  message in its response (L47-49). A cross-site link could log a user out.

## 11. ITSM modal (`c17ea70`)

- No logic error found in the status-action or deactivation flows on one page.
- `ItsmDialog.ascx` uses fixed element IDs (`itsmDialog`, `itsmDialogOk`, ...). Two
  instances on one page would collide.
- `ItsmDialog.confirmClick` (L390-410) sets a one-shot flag on the element and
  calls `element.click()` again after Confirm. Category Config relies on this
  (`CategoryConfig.aspx` L771, L838, L1286). The postback path was not run in a
  browser and is unverified.

## Suggested next steps

1. Code fixes needing no owner rule: add a No-Show branch to the Reception View
   chart and replace the `AND 1 = 1` lines; route single-word names in mail
   resend to name matching when the code lookup fails; reset the idle timer on
   click, scroll, touch, and keydown.
2. Owner decisions (pending): first-visit `LastLoginDate` gate (3); first-visit
   consent storage (4); SLA and re-dispatch on priority/category change (5);
   resend permission and BCC row visibility (6); internal-note visibility (7).
   Not yet added to `docs/INDEX.md` §8; they are recorded only here.
3. Deployment checks: deploy `VMS_BranchContacts` and enter SECURITY contacts per
   branch before relying on Security CC; keep `VmsNotifyCombinedMailEnabled` off
   until the external sender reads `CcEmails`/`BccEmails`; run the backflush
   repair scripts in preview mode first in UAT and set the expected counts there.
4. Read-only database checks, each needing an explicit authorization naming the
   environment: count active, signed-in accounts with no hash and no legacy
   password (3); count first-visit users with no stored consent (4); list
   branches with active SECURITY rows (2).
5. Browser check in UAT: confirm the Category Config Deactivate confirmation
   posts back (11).

## Limits

- No build, test, SQL, or browser run. Database shapes, grants, indexes, and
  deployed bodies were not verified.
- Commit attribution comes from `git blame` and `git show` on this branch.
- `Web.config` was not read. The flag state in it is unknown.
