2# SVPMS — Detailed Report: System Flow, Bugs & QR Workflow

**Project:** Smart Visitor Pass Management System (SVPMS)
**Stack:** ASP.NET Web Forms (.NET Framework 4.7.2) + MySQL/MariaDB (`dotnet` DB) + jQuery/Bootstrap front-end + a JSON API handler (`api.ashx`)
**Report date:** 2026-11-29
**Scope:** End-to-end visitor flow, the digital QR pass workflow, and a verified bug register.

---

## 0. Executive Summary

SVPMS is a Web Forms portal with a single hand-written JSON endpoint (`api.ashx`) that fronts a MySQL database. The UI is mostly client-rendered: page code-behind is empty and all behaviour lives in `assets/js/*.js`, while `app.js` mirrors database tables into `localStorage` on every page load.

The happy path works, but the system has **serious security and data-consistency defects**. The most important:

| # | Severity | Issue (one line) |
|---|----------|------------------|
| BUG-1 | **Critical** | Unauthenticated OTP endpoint leaks the OTP and lets anyone verify/advance any visitor pass. |
| BUG-2 | **Critical** | Public self-registration accepts an arbitrary `status`, so a visitor can self-approve. |
| BUG-3 | **High** | Receptionist-generated QR passes are unusable — the QR encodes an ID that does not exist in the DB. |
| BUG-4 | **High** | Public `get_visitor_by_id` exposes visitor PII; Pass IDs are guessable. |
| BUG-5 | **High** | Public `register_user` lets anyone create a staff account. |
| BUG-6 | **High** | The server-side page guard is a no-op when no session exists; access is gated by forgeable `localStorage`. |
| BUG-7 | Medium | Unsalted SHA-256 password hashing plus a plaintext-accepting verifier. |
| BUG-8 | Medium | Visitors with status `Pass Generated` see an empty QR on the tracking page. |
| BUG-9 | Medium | Two sources of truth (`localStorage` vs DB) with silent overwrite on every load. |
| BUG-10 | Medium | Gate check-in/out hard-code `gateId = 1`; per-gate analytics are wrong. |
| BUG-11 | Low/Med | QR payload is a bare, unsigned Pass ID; the stronger `QrToken` is never used. |
| BUG-12 | Low | Status vocabulary sprawl (`Pending`/`Pending Review`, `Exited`/`Completed`, …). |
| BUG-13 | Low | Duplicate-registration check depends on client date-string format. |
| BUG-14 | Medium | Gate "Deny Entry" action is never persisted to the database. |

> **Verification note:** An earlier pass over this project flagged *schema drift* (missing `EmailVerified`/`VerificationOtp`) and *"no server-side auth at all"*. Both are **no longer true in the current code**: the columns exist ([database_schema.sql:125-127](file:///c:/Users/admin/source/repos/main.site/main.site/database_schema.sql#L125-L127)) and a session/role check exists ([api.ashx.cs:212-254](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L212-L254)). This report reflects the code as it is today.

---

## 1. Architecture

```
Browser (aspx + assets/js)
   │  fetch()  JSON
   ▼
api.ashx  →  ApiHandler (api.ashx.cs)
   │  IRequiresSessionState  (ASP.NET Session for auth)
   │
   ├─ IsActionAuthorized()  (public whitelist vs. session role)
   ├─ switch(action) → HandleXxx(...)   (~30 handlers)
   ▼
DbHelper (MySqlConnector, parameterised SQL)
   ▼
MySQL `dotnet`  (tbl_Users, tbl_Roles, tbl_Buildings, tbl_Departments,
                 tbl_Employees, tbl_Gates, tbl_Visitors, tbl_VisitorLogs,
                 tbl_Blacklist, tbl_IncidentReports)
```

- **API entry:** [api.ashx.cs:16-210](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L16-L210). Action is taken from `?action=` or the JSON body.
- **Auth gate:** [api.ashx.cs:212-254](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L212-L254). A public whitelist bypasses the session check; all other actions require `Session["Role"]`.
- **DB helper:** [DbHelper.cs](file:///c:/Users/admin/source/repos/main.site/main.site/DbHelper.cs) (parameterised queries; SHA-256 hashing).
- **Client engine:** [app.js](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/app.js) exposes `window.SVPMS.{apiGet,apiPost,syncWithDatabase}` and mirrors tables into `localStorage`.
- **Roles:** Admin(1), Receptionist(2), Security(3), Host(4) — [database_schema.sql:188-192](file:///c:/Users/admin/source/repos/main.site/main.site/database_schema.sql#L188-L192).

---

## 2. End-to-End Flow

### 2.1 Authentication & session bootstrap
1. Staff log in via [login.aspx.cs:18-115](file:///c:/Users/admin/source/repos/main.site/main.site/login.aspx.cs#L18-L115) (server-side, sets `Session[...]`) **or** the API `login` handler [api.ashx.cs:1071-1131](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L1071-L1131), **or** the client-only fallback in [auth.js:18-65](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/auth.js#L18-L65).
2. On success the role/name are mirrored to `localStorage` (`svpms_role`, `svpms_name`, `svpms_logged_in`) and the user is redirected by role (admin → `admin/dashboard.aspx`, reception/host → `receptionist/dashboard.aspx`, security → `security/dashboard.aspx`).
3. Every staff page load runs `syncWithDatabase()` ([app.js:45-99](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/app.js#L45-L99)), which pulls visitors/employees/departments/buildings/gates/blacklist/KPIs and writes them into `localStorage`, then fires `svpms:synced`.

### 2.2 Visitor registration (two entry points)
**A. Public self-registration** — `visitor/register.aspx` + [visitor.js:16-80](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js#L16-L80)
- Builds a local id `VIS-2026-######`, saves to `localStorage`, POSTs `register_visitor` with `status:"Pending Review"`, then redirects to `status.aspx?visitorId=…`.

**B. Receptionist registration** — `receptionist/register-visitor.aspx` (wizard) & `receptionist/walk-in.aspx` + [receptionist.js:9-116](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/receptionist.js#L9-L116)
- Builds a local id `VP-26xxxx` (wizard) or `VP-WIxxxx` (walk-in), saves to `localStorage`, POSTs `register_visitor` with `status:"Approved"`, then redirects to `generate-qr.aspx`.

### 2.3 Approval (review queue)
- `receptionist/approvals.aspx` (and `admin/approvals.aspx`) filter `localStorage` for statuses `Pending / Pending Review / Under Verification / Pending Approval` ([approvals.aspx:31-50](file:///c:/Users/admin/source/repos/main.site/main.site/receptionist/approvals.aspx#L31-L50)).
- **Approve** → `update_visitor_status` `{status:"Approved"}` ([app.js:185-201](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/app.js#L185-L201)).
- **Reject** → `update_visitor_status` `{status:"Rejected", reason}` ([app.js:203-240](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/app.js#L203-L240)).
- **Request correction** → `update_visitor_status` `{status:"Under Verification", reason}` ([app.js:242-271](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/app.js#L242-L271)).

### 2.4 Email verification (unlocks the QR)
Backed by `tbl_Visitors.EmailVerified`, `VerificationOtp`, `OtpExpiresAt`.
- `send_email_otp` → stores a 6-digit OTP, 15-min expiry ([api.ashx.cs:1186-1256](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L1186-L1256)).
- `verify_email_otp` → sets `EmailVerified = 1`; if the current status is `Approved` it advances to `Pass Generated` ([api.ashx.cs:1258-1310](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L1258-L1310)).
- `send_qr_email` → emails the pass details, but **only after** `EmailVerified = 1` ([api.ashx.cs:1312-1377](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L1312-L1377)).

### 2.5 Gate scan → Entry → Exit
- `security/scanner.aspx` + [security.js:11-143](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/security.js#L11-L143): calls `verify_pass(token)`, alerts on blacklist, then routes by status:
  - `Approved`/`Pass Generated` → `entry-verification.aspx`
  - `Inside`/`Checked In` → `exit-verification.aspx`
  - `Pending*` → denied; `Rejected`/`Cancelled` → blocked; `Exited`/`Completed`/`Expired` → inactive.
- **Entry** — [entry-verification.aspx.cs](file:///c:/Users/admin/source/repos/main.site/main.site/security/entry-verification.aspx.cs) + [security.js:146-291](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/security.js#L146-L291): "Allow Entry" → `gate_checkin`; server enforces blacklist, not-already-inside, status ∈ {Approved, Pass Generated}, and not-past visit date, then sets `Status='Inside'`, `EntryTime=NOW()` and writes a `Check-In` log ([api.ashx.cs:814-892](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L814-L892)).
- **Exit** — [exit-verification.aspx.cs](file:///c:/Users/admin/source/repos/main.site/main.site/security/exit-verification.aspx.cs) + [security.js:319-456](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/security.js#L319-L456): "Confirm Exit" → `gate_checkout`; server requires the visitor be `Inside`, then sets `Status='Completed'`, `ExitTime=NOW()` and writes a `Check-Out` log ([api.ashx.cs:894-944](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L894-L944)).

### 2.6 Reporting / audit
- `get_logs`, `get_kpis`, `get_blacklist`/`add_blacklist`/`revoke_blacklist`, `get_incidents`/`save_incident`, `get_options` — see [api.ashx.cs:256-1068](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L256-L1068).

---

## 3. The QR Workflow (detailed)

The QR pass is the core artefact. There are **three places** that render a QR and **one** that consumes it.

### 3.1 Where QRs are generated
| Surface | File | Payload |
|---|---|---|
| Receptionist "Generate QR Pass" | [receptionist.js:254-292](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/receptionist.js#L254-L292) + [generate-qr.aspx](file:///c:/Users/admin/source/repos/main.site/main.site/receptionist/generate-qr.aspx) | `visitor.id` |
| Visitor tracking timeline | [visitor.js:172-309](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js#L172-L309) | `visitor.id` |
| Public QR pass page | [visitor/qr-pass.aspx:93-224](file:///c:/Users/admin/source/repos/main.site/main.site/visitor/qr-pass.aspx#L93-L224) | `passId` |
| Printed badge | [receptionist.js:183-251](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/receptionist.js#L183-L251) | `visitor.id` |

All use the local library `assets/js/qrcode.min.js` (fallback to `api.qrserver.com`). **The payload is always the plain Pass ID** — never the `QrToken`.

### 3.2 The email-verification gate around the QR
`generate-qr.aspx` renders the QR **only when the visitor is email-verified** ([generate-qr.aspx:288-317](file:///c:/Users/admin/source/repos/main.site/main.site/receptionist/generate-qr.aspx#L288-L317)):
- Not verified → the QR area is covered by `qr-locked-overlay` and the OTP controls are shown.
- `sendEmailOtp()` → `send_email_otp` → user types the code → `verifyEmailOtp()` → `verify_email_otp` → on success the QR is drawn and status may become `Pass Generated`.

`visitor/qr-pass.aspx` implements the same gate client-side: it hides the QR and shows the OTP form until `EmailVerified == 1` ([qr-pass.aspx:150-219](file:///c:/Users/admin/source/repos/main.site/main.site/visitor/qr-pass.aspx#L150-L219)).

Config flag `RequireEmailVerificationForQr = true` exists in [Web.config:12](file:///c:/Users/admin/source/repos/main.site/main.site/Web.config#L12), but the enforcement is essentially the `EmailVerified` check in `send_qr_email` — the QR is otherwise drawn purely client-side.

### 3.3 Scanning & verification
`verify_pass` ([api.ashx.cs:766-812](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L766-L812)) looks the visitor up by **`PassId` OR `QrToken` OR `VisitorId`**, then checks the active blacklist and returns the visitor. The scanner JS then routes by status and hands off to entry/exit verification, where the actual `gate_checkin`/`gate_checkout` state transitions and audit logs occur.

### 3.4 QR workflow diagram
```
Registration (public / receptionist)
        │  status: Pending Review  |  Approved
        ▼
  Approval (receptionist/admin)  ──update_visitor_status──►  Approved
        ▼
  Email verification (OTP)        ──verify_email_otp──────►  EmailVerified=1
        ▼                                                    status: Approved→Pass Generated
  QR rendered (payload = PassId)  ◄── only if EmailVerified=1
        ▼
  Gate scan  ──verify_pass(PassId|QrToken)──►  blacklist?  → ALERT
        │                                       status?     → route
        ▼
  entry-verification ──gate_checkin──►  Inside (+EntryTime, Check-In log)
        ▼
  exit-verification  ──gate_checkout──► Completed (+ExitTime, Check-Out log)
```

### 3.5 QR workflow defects (cross-reference)
- **BUG-3** — receptionist QR encodes a local `VP-26…` id that is *not* the DB `PassId`, so scanning fails.
- **BUG-8** — the tracking timeline shows the QR card for `Pass Generated` but only *draws* it for `Approved`/`Inside`.
- **BUG-11** — the QR carries a bare, unsigned Pass ID; `QrToken` (the stronger secret) is unused, so a copied ID is replayable.
- **BUG-1** — the OTP gate that is supposed to protect the QR can be satisfied by any unauthenticated caller.

---

## 4. Bug Register (verified)

Legend: **Evidence** = exact file/line in the current code.

### BUG-1 — Critical — Unauthenticated OTP leak → pass takeover
- `send_email_otp` and `verify_email_otp` are in the **public** whitelist ([api.ashx.cs:227-228](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L227-L228)).
- SMTP is **not configured** by default (`SmtpUser`/`SmtpPass` are empty — [Web.config:16-17](file:///c:/Users/admin/source/repos/main.site/main.site/Web.config#L16-L17); `IsSmtpConfigured()` requires both — [EmailHelper.cs:12-17](file:///c:/Users/admin/source/repos/main.site/main.site/EmailHelper.cs#L12-L17)).
- When sending fails, the handler returns the raw code to the caller: `demoOtp = sent ? null : otp` ([api.ashx.cs:1251](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L1251)).
- `verify_email_otp` is public and sets `EmailVerified=1`, advancing `Approved → Pass Generated` ([api.ashx.cs:1296-1301](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L1296-L1301)).
- **Impact:** anyone who knows/guesses a PassId can call `send_email_otp`, read the OTP from the JSON response, and call `verify_email_otp` to verify/advance that pass — defeating the QR email-verification gate.
- **Fix:** require staff (or the visitor's own authenticated session) for these actions; never echo the OTP in production responses; deliver codes only out-of-band.

### BUG-2 — Critical — Public registration accepts an arbitrary status
- `register_visitor` is public ([api.ashx.cs:225](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L225)) and takes `status` straight from the body (default `"Pending"`) and inserts it verbatim ([api.ashx.cs:633](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L633), [api.ashx.cs:693-715](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L693-L715)).
- **Impact:** a visitor can POST `{"status":"Approved"}` (or `Pass Generated`/`Inside`) and bypass the entire approval workflow.
- **Fix:** on the public path, force `status = 'Pending Review'` server-side; only staff actions may set `Approved`/`Rejected`.

### BUG-3 — High — Receptionist QR pass encodes a non-existent Pass ID
- Receptionist wizard builds a local id `VP-26xxxx` ([receptionist.js:35](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/receptionist.js#L35)); walk-in builds `VP-WI…` ([receptionist.js:86](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/receptionist.js#L86)).
- `saveVisitorToLocalStorage` POSTs to `register_visitor` but **ignores the returned `passId`** ([receptionist.js:172-180](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/receptionist.js#L172-L180)).
- The API ignores the client id and generates `VIS-2026-######` ([api.ashx.cs:674-691](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L674-L691)).
- The QR encodes `visitor.id` ([receptionist.js:284](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/receptionist.js#L284); [visitor.js:299](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js#L299)), i.e. the local `VP-26…` id → `verify_pass` finds nothing → "Pass token not found or invalid" ([api.ashx.cs:788](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L788)).
- **Impact:** receptionist-issued QR codes fail at the gate; `update_visitor_status` for these visitors is a silent no-op (unknown PassId).
- **Fix:** reconcile the server-generated `passId` back into the UI/local object (or let the receptionist submit a validated id); unify the ID format across public + receptionist paths.

### BUG-4 — High — Public visitor lookup exposes PII; IDs are guessable
- `get_visitor_by_id` is public ([api.ashx.cs:226](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L226)) and returns name, email, phone, company, photo, **ID-proof URL** and **QrToken** ([api.ashx.cs:592-620](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L592-L620)).
- Pass IDs are `VIS-2026-` + 6 digits ([api.ashx.cs:679](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L679)) ≈ 900k combinations.
- **Impact:** unauthenticated enumeration of visitor PII and QR tokens.
- **Fix:** require a per-visitor secret for lookup; do not return `IdProofUrl`/`QrToken` on public responses; rate-limit.

### BUG-5 — High — Open staff-account creation
- `register_user` is public ([api.ashx.cs:219](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L219)); it only downgrades `roleId 1 → 2` for non-admins ([api.ashx.cs:1140-1145](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L1140-L1145)).
- **Impact:** anyone can create Receptionist/Security/Host accounts (only Admin is blocked).
- **Fix:** require an Admin session or an invite token to create users.

### BUG-6 — High — Page access control is client-side and bypassable
- The server guard only redirects when a role exists: `if (Session["Role"] != null) { … }` — [Portal.Master.cs:8-30](file:///c:/Users/admin/source/repos/main.site/main.site/Portal.Master.cs#L8-L30). With **no** session (the interesting case) it never blocks.
- Actual gating is `checkSession()` reading `localStorage` ([auth.js:82-130](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/auth.js#L82-L130)), which is forgeable, plus a hardcoded `DEMO_USERS` login fallback ([auth.js:3-7](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/auth.js#L3-L7), [auth.js:47-63](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/auth.js#L47-L63)).
- Some staff consoles render **from `localStorage` only** (e.g. approvals list — [approvals.aspx:31-50](file:///c:/Users/admin/source/repos/main.site/main.site/receptionist/approvals.aspx#L31-L50); QR details — [receptionist.js:254-292](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/receptionist.js#L254-L292)).
- **Impact:** by setting `localStorage` (or using the demo credentials) a user can render any staff dashboard. Protected **API** calls still 403, so live DB reads are protected — but cached data and QR rendering are not.
- **Fix:** in `Portal.Master.cs`, redirect to login whenever `Session["Role"]` is null for `/admin`, `/receptionist`, `/security`; remove the demo-login fallback in production.

### BUG-7 — Medium — Weak password hashing
- `HashPassword` = unsalted SHA-256 with a fixed salt `"SVPMS_SALT_"` ([DbHelper.cs:108-121](file:///c:/Users/admin/source/repos/main.site/main.site/DbHelper.cs#L108-L121)); `VerifyPassword` also accepts the stored value as **plaintext** ([DbHelper.cs:123-129](file:///c:/Users/admin/source/repos/main.site/main.site/DbHelper.cs#L123-L129)); seed users store plaintext ([database_schema.sql:195-198](file:///c:/Users/admin/source/repos/main.site/main.site/database_schema.sql#L195-L198)).
- **Impact:** rainbow-table/offline cracking; any legacy plaintext row is accepted.
- **Fix:** per-user salted hashing (PBKDF2/bcrypt) and remove the plaintext branch.

### BUG-8 — Medium — `Pass Generated` visitors get an empty QR on the tracking page
- The card is shown for Approved/PassGenerated/Inside ([visitor.js:172-199](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js#L172-L199)) but the QR is drawn only when `status === 'Approved' || status === 'Inside'` ([visitor.js:296](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js#L296)). A visitor advanced to `Pass Generated` by OTP sees an empty canvas.
- Related: the status-chip class is built with `.toLowerCase()` here ([visitor.js:191](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js#L191), [visitor.js:211](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js#L211)) but with spaces→dashes in [generate-qr.aspx:271](file:///c:/Users/admin/source/repos/main.site/main.site/receptionist/generate-qr.aspx#L271) → inconsistent CSS classes.
- **Fix:** include `Pass Generated` (case-insensitive) in the render condition; normalise the chip class.

### BUG-9 — Medium — `localStorage` vs DB: silent overwrite & stale IDs
- `syncWithDatabase()` replaces `svpms_visitors` with DB rows on every load ([app.js:45-51](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/app.js#L45-L51)), so locally-registered visitors whose local id ≠ DB `PassId` are dropped/re-keyed.
- Public registration sets `newVisitor.id = res.passId` **without re-saving** to `localStorage` ([visitor.js:58-68](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js#L58-L68)), leaving a stale id in cache.
- **Impact:** status/QR lookups transiently fail or show "Guest Visitor" fallbacks; records appear to vanish then reappear with a new id.
- **Fix:** reconcile ids at registration; treat the DB as the single source of truth.

### BUG-10 — Medium — Gate check-in/out hard-code `gateId = 1`
- Client posts `gateId: 1` for both flows ([security.js:247](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/security.js#L247), [security.js:412](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/security.js#L412)); the API also defaults to 1 ([api.ashx.cs:818](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L818), [api.ashx.cs:898](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L898)).
- **Impact:** all audit logs are attributed to Gate A; per-gate analytics are wrong.
- **Fix:** let the officer pick a gate (options from `get_options`) and pass the real `gateId`.

### BUG-11 — Low/Med — QR carries an unsigned, replayable Pass ID
- The QR payload is the bare PassId ([visitor.js:299](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js#L299), [generate-qr.aspx:385](file:///c:/Users/admin/source/repos/main.site/main.site/receptionist/generate-qr.aspx#L385), [qr-pass.aspx:173](file:///c:/Users/admin/source/repos/main.site/main.site/visitor/qr-pass.aspx#L173)); `verify_pass` *accepts* `QrToken` ([api.ashx.cs:780-782](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L780-L782)) but the QR never contains it.
- **Fix:** encode `QrToken` (or a signed payload) and validate it; rotate/expire.

### BUG-12 — Low — Status vocabulary sprawl (fragile but currently tolerated)
- Values in play: `Pending`, `Pending Review`, `Under Verification`, `Pending Approval`, `Approved`, `Pass Generated`, `Inside`, `Checked In`, `Exited`, `Completed`, `Rejected`, `Cancelled`, `Expired`, `Draft` ([database_schema.sql:121](file:///c:/Users/admin/source/repos/main.site/main.site/database_schema.sql#L121); seed uses `Pending`/`Exited` at [database_schema.sql:240-242](file:///c:/Users/admin/source/repos/main.site/main.site/database_schema.sql#L240-L242)).
- Queues/aggregations defensively include both spellings ([api.ashx.cs:261](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L261), [api.ashx.cs:580](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L580)), which is why it works today, but there is no DB constraint.
- **Fix:** normalise to one canonical set (enum or lookup table).

### BUG-13 — Low — Duplicate-registration check depends on client date format
- Duplicate detection compares `VisitDate = @vd` using the raw body string ([api.ashx.cs:661-672](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs#L661-L672)); a non-ISO format won't match and duplicates slip through; the check is also non-transactional.
- **Fix:** parse to a date server-side and/or add a DB-level guard.

### BUG-14 — Medium — Gate "Deny Entry" is never persisted
- `rejectVisitorEntry` mutates `localStorage` only; it does **not** call the API ([security.js:293-316](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/security.js#L293-L316)), unlike the approve path.
- **Impact:** the DB status stays `Approved`; the visitor can still be checked in later and no denial audit exists.
- **Fix:** persist the denial (status/log/incident) via the API.

---

## 5. Recommendations (priority order)

1. **Lock down the OTP + registration endpoints (BUG-1, BUG-2, BUG-5).** Move `send_email_otp`/`verify_email_otp` behind auth, never return the OTP in the response, and force server-side status on public registration. This closes the pass-takeover and self-approval paths.
2. **Fix the ID model (BUG-3, BUG-9).** One Pass-ID scheme server-generated and always echoed back; UI reconciles it. This makes receptionist QR codes actually scannable.
3. **Reinforce access control (BUG-6, BUG-4).** Server-side redirect when unauthenticated; remove the demo login; require a secret for `get_visitor_by_id` and stop returning ID-proof/token.
4. **Harden credentials (BUG-7).** Per-user salted hashing; drop the plaintext branch.
5. **Correct the QR/audit behaviour (BUG-8, BUG-10, BUG-11, BUG-14).** Draw QR for `Pass Generated`, use the real gate, sign the QR payload, persist gate denials.
6. **Normalise statuses (BUG-12, BUG-13).** Single canonical vocabulary + DB constraint.

---

## 6. Artefacts reviewed
- API: [api.ashx.cs](file:///c:/Users/admin/source/repos/main.site/main.site/api.ashx.cs) · [DbHelper.cs](file:///c:/Users/admin/source/repos/main.site/main.site/DbHelper.cs) · [EmailHelper.cs](file:///c:/Users/admin/source/repos/main.site/main.site/EmailHelper.cs) · [Web.config](file:///c:/Users/admin/source/repos/main.site/main.site/Web.config)
- Schema: [database_schema.sql](file:///c:/Users/admin/source/repos/main.site/main.site/database_schema.sql)
- Auth/pages: [login.aspx.cs](file:///c:/Users/admin/source/repos/main.site/main.site/login.aspx.cs) · [Portal.Master.cs](file:///c:/Users/admin/source/repos/main.site/main.site/Portal.Master.cs) · [Portal.Master](file:///c:/Users/admin/source/repos/main.site/main.site/Portal.Master)
- QR: [generate-qr.aspx](file:///c:/Users/admin/source/repos/main.site/main.site/receptionist/generate-qr.aspx) · [qr-pass.aspx](file:///c:/Users/admin/source/repos/main.site/main.site/visitor/qr-pass.aspx)
- JS: [app.js](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/app.js) · [auth.js](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/auth.js) · [visitor.js](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/visitor.js) · [receptionist.js](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/receptionist.js) · [security.js](file:///c:/Users/admin/source/repos/main.site/main.site/assets/js/security.js)
