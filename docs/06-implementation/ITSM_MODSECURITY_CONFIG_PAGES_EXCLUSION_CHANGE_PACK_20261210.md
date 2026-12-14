# ITSM ModSecurity false-positive exclusion — change pack (not applied)

| Field | Value |
| --- | --- |
| Date | 2026-12-10 |
| Domain | `ailqaqc.aminruptechnologies.co.in` |
| Server | `MUMANMOAPP01` (Plesk + IIS; ModSecurity 2.9.15; OWASP CRS 4.28.0) |
| Application paths | `/ITSM/UI/{Category,Sla,SupportGroup,Approval}Config.aspx` |
| Status | **NOT APPLIED.** Pending hosting-admin verification of placement, then owner approval to apply. |
| This workstation | Developer repo only — **no** LIVE IIS / Plesk / SQL change was made from here. |

This pack does **not** authorize deployment. It records the verified syntax, rejected alternatives, rollback, and post-apply validation checklist.

---

## 1. Confirmed false-positive mechanism (CRS 4.28.0)

From OWASP CRS `REQUEST-930-APPLICATION-ATTACK-LFI.conf` (v4.28.0):

| Rule | Phase | Inspects | Data file | Why these pages trip |
| --- | --- | --- | --- | --- |
| **930130** | 1 | `REQUEST_FILENAME` | `restricted-files.data` | Phrase match on **`config.asp`** (listed in that data file). `CategoryConfig.aspx` contains that substring. |
| **930121** | 1 (paranoia level ≥ 2) | `REQUEST_HEADERS:Referer` **and** `User-Agent` | `lfi-os-files.data` | Same **`config.asp`** token is also listed in `lfi-os-files.data`. Fires when **Referer** (typical) points at a `*Config.aspx` URL — e.g. postback or navigation between config pages. User-Agent is left inspected. |
| **949110** | anomaly evaluation | Total inbound anomaly score | — | **Consequence** of the above scores — **do not disable**. Removing 930130/930121 contribution for these requests is enough. |

Application RBAC and root `Web.config` do not produce classic IIS/ModSecurity 403 for these pages (see prior localhost + LIVE diagnostic and local Web.config investigation).

---

## 2. Mechanism verification (Plesk-supported)

### 2.1 Rejected options (do not use)

| Option | Why rejected |
| --- | --- |
| Domain **Switch off security rules** for `930130` / `930121` | Plesk-supported ([KB](https://support.plesk.com/hc/en-us/articles/12377453278871-How-to-disable-specific-Web-Application-Firewall-ModSecurity-rules-in-Plesk)) but **domain-wide** — disables the rules for all URLs on the site, not only the four paths. |
| Disable ModSecurity for the domain / server | Violates “preserve all other OWASP CRS protections.” |
| Switch off / remove **949110** | Violates explicit requirement; 949110 is the anomaly block, not the root FP. |
| Edit generated CRS bodies (`REQUEST-930-…`, `restricted-files.data`, etc.) | Violates “do not edit generated CRS rule files”; broken by CRS updates. |
| Global `SecRuleRemoveById 930130` / `930121` without path match | Same overbreadth as Switch off. |

### 2.2 Accepted approach

Use **runtime** exclusions (`ctl:ruleRemoveById` / `ctl:ruleRemoveTargetById`) in **phase:1**, evaluated **before** CRS rule IDs 930130 / 930121, scoped to:

1. This domain’s hostname, and  
2. The four exact ITSM configuration URL paths.

OWASP CRS placement rule ([False positives and tuning](https://coreruleset.github.io/documentation/2-how-crs-works/2-3-false-positives-and-tuning/index.html); `REQUEST-900-EXCLUSION-RULES-BEFORE-CRS.conf.example`):

- `ctl:ruleRemoveById` / `ctl:ruleRemoveTargetById` → **before** CRS  
- `SecRuleRemoveById` → after CRS (and is configure-time / too coarse here)

### 2.3 Plesk Windows placement — **pre-apply gate (host must confirm)**

Plesk documents two relevant surfaces (Linux **and** Windows):

1. **Domain** → Web Application Firewall (ModSecurity) → Switch off security rules — **not used** (too broad).  
2. **Tools & Settings** → Web Application Firewall (ModSecurity) → **Settings** → **Custom Directives** ([KB](https://support.plesk.com/hc/en-us/articles/12388798361495-How-to-add-a-custom-rule-to-Web-Application-Firewall-ModSecurity-in-Plesk); Windows CLI: `plesk bin server_pref.exe --update-web-app-firewall -waf-additional-settings "C:\path\to\file"`).

Custom Directives are **server-wide** in Plesk. Per-domain scope is achieved by matching `SERVER_NAME` inside the SecRule (required).

**Preferred placement on this host (CRS-correct for `ctl:`):**

`%plesk_dir%\ModSecurity\rules\modsecurity_crs-plesk\rules\REQUEST-900-EXCLUSION-RULES-BEFORE-CRS.conf`

(Typical expand: `C:\Program Files (x86)\Plesk\ModSecurity\rules\modsecurity_crs-plesk\rules\`.)  
If only `REQUEST-900-EXCLUSION-RULES-BEFORE-CRS.conf.example` exists, **copy/rename** to `.conf` (OWASP install practice). That file is the **local exclusion** slot; it is **not** a generated `REQUEST-930` / `949` rule body. Confirm it is actually `Include`d and survives CRS auto-update on this Plesk build; keep an external backup if updates overwrite it.

**Custom Directives** remain a Plesk-supported alternative **only if** the host confirms they load **before** CRS. If they load after CRS, `ctl:ruleRemoveById` / `ctl:ruleRemoveTargetById` may be ineffective — do not use that slot blindly.

**Host-admin must verify before apply:**

1. Backup current Custom Directives text **and** any existing `REQUEST-900-…conf` content.  
2. Confirm the chosen include loads **before** CRS on this Windows build.  
3. Confirm detection paranoia level ≥ 2 (otherwise 930121 is inactive and only 930130 matters).  
4. Windows audit log path (Plesk docs): `%plesk_dir%ModSecurity\vhosts\<domain-GUID>\logs` (also via Domains → Logs → `audit.log`).

**Apply is blocked until steps 1–2 are confirmed on `MUMANMOAPP01`.**

---

## 3. Exact exclusion syntax (proposed)

Unique custom IDs in the operator range (must not collide with existing custom IDs on the server — host to `grep`/`findstr` before apply).

### 3.1 Rule 930130 — remove entire rule only for the four paths

```apache
# ITSM Config ASPX — 930130 FP (filename contains "config.asp")
# Domain: ailqaqc.aminruptechnologies.co.in only
# Do NOT disable 949110. Do NOT Switch off 930130 domain-wide.
SecRule SERVER_NAME "@rx (?i)^ailqaqc\.aminruptechnologies\.co\.in$" \
    "id:1009301301,\
    phase:1,\
    pass,\
    nolog,\
    t:none,\
    chain"
SecRule REQUEST_URI "@rx (?i)^/ITSM/UI/(?:CategoryConfig|SlaConfig|SupportGroupConfig|ApprovalConfig)\.aspx(?:$|\?)" \
    "t:none,\
    ctl:ruleRemoveById=930130"
```

### 3.2 Rule 930121 — remove **Referer** target only (not User-Agent), scoped to the four paths

Requirement reading: exclude **930121** only for the **Referer** false-positive, and only in connection with the four ITSM Config URLs — not a domain-wide rule disable, and not stripping User-Agent from 930121.

**Primary (first apply):** when the **request URI** is one of the four Config pages, stop 930121 from inspecting Referer (covers postbacks and Config→Config navigation while on those pages).

```apache
# ITSM Config ASPX — 930121 FP: strip Referer target only (path-scoped)
SecRule SERVER_NAME "@rx (?i)^ailqaqc\.aminruptechnologies\.co\.in$" \
    "id:1009301211,\
    phase:1,\
    pass,\
    nolog,\
    t:none,\
    chain"
SecRule REQUEST_URI "@rx (?i)^/ITSM/UI/(?:CategoryConfig|SlaConfig|SupportGroupConfig|ApprovalConfig)\.aspx(?:$|\?)" \
    "t:none,\
    ctl:ruleRemoveTargetById=930121;REQUEST_HEADERS:Referer"
```

### 3.3 Optional follow-up (only if audit still shows 930121 after §3.1–3.2)

If navigation **from** a Config page **to** TicketList/CreateTicket (or home) still scores 930121 because **Referer** contains `*Config.aspx`, add a Referer-keyed exclusion (same pattern as the WordPress CRS exclusion plugin). TicketList already works in prior evidence; add this only if post-apply audit proves the gap.

```apache
# OPTIONAL — Referer itself is one of the four Config URLs
SecRule SERVER_NAME "@rx (?i)^ailqaqc\.aminruptechnologies\.co\.in$" \
    "id:1009301212,\
    phase:1,\
    pass,\
    nolog,\
    t:none,\
    chain"
SecRule REQUEST_HEADERS:Referer "@rx (?i)/ITSM/UI/(?:CategoryConfig|SlaConfig|SupportGroupConfig|ApprovalConfig)\.aspx" \
    "t:none,\
    ctl:ruleRemoveTargetById=930121;REQUEST_HEADERS:Referer"
```

Do **not** add §3.3 in the first change unless evidence requires it.

### 3.4 Explicit non-goals in this snippet

- No `ctl:ruleRemoveById=949110`  
- No `SecRuleEngine Off`  
- No edits to `REQUEST-930-*.conf` or `*.data` lists  

---

## 4. Apply procedure (hosting administrator)

1. **Backup**  
   - Export / copy current ModSecurity Custom Directives text.  
   - If using `REQUEST-900-EXCLUSION-RULES-BEFORE-CRS.conf`, copy the file with timestamp.  
   - Note current WAF mode (On / Detection only) — leave **On** unless owner directs otherwise.  
2. **Verify placement** (§2.3). Stop if `ctl:` would load after CRS.  
3. **Check ID collision** for `1009301301` and `1009301211`.  
4. **Append** §3.1 and §3.2 exactly (do not replace unrelated directives).  
5. **Apply** via Plesk UI **Apply** or Windows:  
   `plesk bin server_pref.exe --update-web-app-firewall -waf-rule-engine on -waf-additional-settings "C:\path\to\itsm-exclusion.conf"`  
   (Only if this is how Custom Directives are updated on this host; prefer UI when directives are already managed there.)  
6. Confirm IIS / ModSecurity reload succeeded (no config parse error).  
7. Run validation (§5).  
8. Fill evidence table (§6); leave signature blank until observed.

---

## 5. Validation checklist (after apply — AHO445)

| # | Check | Expected | Result (fill on apply) |
| --- | --- | --- | --- |
| V1 | `GET /ITSM/UI/CategoryConfig.aspx` as AHO445 | HTTP **200**, ASP.NET Category Config UI | |
| V2 | `GET /ITSM/UI/SlaConfig.aspx` | HTTP **200**, SLA Config UI | |
| V3 | `GET /ITSM/UI/SupportGroupConfig.aspx` | HTTP **200**, Support Groups UI | |
| V4 | `GET /ITSM/UI/ApprovalConfig.aspx` | HTTP **200**, Approval Config UI | |
| V5 | `GET /ITSM/UI/TicketList.aspx` | HTTP **200** (regression) | |
| V6 | `GET /ITSM/UI/CreateTicket.aspx` | HTTP **200** (regression) | |
| V7 | ModSecurity audit for those Config GETs | **No** new matches of `930130` / `930121` for these legitimate requests; **no** `949110` driven by those FPs | |
| V8 | Spot-check unrelated blocked probe (e.g. known LFI path outside allowlist) | Still blocked / scored — WAF still **On** | |
| V9 | Confirm 949110 still present in CRS / not in Switch-off list | Present / active | |

Do not submit config forms or mutate LIVE data during this access validation unless separately authorized.

---

## 6. Rollback

1. Restore the pre-change Custom Directives / `REQUEST-900-…` backup from §4 step 1.  
2. Remove only IDs `1009301301`, `1009301211` (and `1009301212` if added).  
3. Apply / reload ModSecurity.  
4. Confirm Config pages return to prior 403 behavior (proves rollback), then TicketList/CreateTicket still 200.  
5. Record rollback time and operator.

---

## 7. Evidence / signatures

| Item | Value |
| --- | --- |
| Placement verified (before CRS)? | **Pending host** |
| Applied by | |
| Applied at (IST) | |
| Backup path / filename | |
| Validation V1–V9 | **Not executed in this pack** (exclusion not applied) |
| Owner approval to apply | **Required** |

---

## 8. Relation to prior diagnostics

| Record | Relevance |
| --- | --- |
| `docs/06-implementation/ITSM_LOCALHOST_LIVE_DB_CONFIG_ACCESS_DIAGNOSTIC_20261210.md` | Same four pages HTTP 200 under IIS Express + LIVE DB → not app RBAC. |
| Local Web.config / publish transform investigation (2026-12-10 session) | No path-specific ASP.NET deny for Config pages. |
| Quoted DEF-P1B-001 (UAT hosting 403) | Classic edge deny; this pack addresses the confirmed ModSecurity CRS false positive on the parallel LIVE site. |
