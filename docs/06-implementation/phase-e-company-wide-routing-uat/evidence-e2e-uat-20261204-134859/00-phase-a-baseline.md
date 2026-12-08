# Phase A — Application Access and Baseline

| Field | Value |
|---|---|
| Test ID | A-01 |
| Test date/time | 2026-12-04 13:48:59 +05:30 (evidence dir created); login page observed ~13:49 IST |
| Environment | https://appsuat.anmolindustries.com |
| Login URL | https://appsuat.anmolindustries.com/login.aspx |
| Account used | none (access check only) |
| Browser | Cursor IDE browser automation |
| Host OS | Microsoft Windows NT 10.0.26200.0 |
| Edge path (host) | C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe |
| Deployment baseline (quoted from release owner) | IIS `qaqcuat` / pool `qaqcuat` / path `D:\anmolapps\qaqcuat` / server `MUMANMOAPP01` / DLL SHA-256 `6D91AA3F55E6E559DB70055FEE5E1B417A66FEEA2E12948931791B385336D51B` |

## Actions

1. Opened login URL without credentials.
2. Confirmed page load, title, and visible identity.
3. Inspected UI for broken layout / missing resources / unexpected error pages.
4. Did **not** enter credentials pending approved UAT credential handoff.

## Expected

UAT login page is accessible and usable.

## Actual

- Page URL: `https://appsuat.anmolindustries.com/login.aspx`
- Page title: **Apps - Anmol Industries**
- Visible identity: **Anmol Industries Limited** heading; Anmol logo; Great Place To Work badge; Login ID / Password fields; Login button; Forgot Password link; footer © 2026 / Powered by IT Department
- Layout: intact; no unexpected error page; no broken UI elements observed in snapshot/screenshot
- Credentials: not entered (approved passwords not yet supplied to this session)

## Result

**PASS** (login page accessibility and identity only)

## Evidence

- `screenshots/A-01-login-page.png`

## Stop note for subsequent phases

Phases B–L require designated UAT account passwords via the approved UAT process. No passwords were guessed, generated, retrieved, or stored in this pack.
