# Login steps — user manual source

| | |
| :--- | :--- |
| **Date** | 15 December 2026 |
| **What this is** | Plain-language source for a Login Steps user manual. Drawn from the Anmol Dristi sign-in page as it behaves after the first-visit change. |
| **What this is not** | A certified release record, a deployment approval, or a decision on any open owner question. Do not treat it as a change to `docs/INDEX.md`. |

**Additive first-login notice (2026-12-23).** The 15 December 2026 capture below still describes First Time Login as a screen where the employee types the reporting manager code, joining date, mobile, and email. That capture is kept. The working-tree login page now fetches those HR details, shows them for confirmation, and lets the employee choose Modify details if a value is wrong. Keep fetched details restores the HR values and returns to confirmation. If official email is blank on the HR record, confirmation stops and asks for an official email address. Email not available is the only skip. Confirmed or corrected values then continue to OTP and password setup. A correction is written to `MST_UserMaster` and to the same per-employee file log that EditEmployee.aspx shows (`Logs/UserEdits/UserLog_<code>.txt`). This note does not authorize deployment.

**Additive email-OTP notice (2026-12-23).** If the employee types an official email, or changes the official email, First Time Login now opens Verify Email before the mobile OTP. The email OTP is queued to `NotificationQueue` with SourceModule `AUTH_OTP`. The typed email is written to HR only after that email OTP is verified. A confirmed HR email, and Email not available with the email left blank, still continue to the mobile OTP. Verify Email and Verify Identity show the employee code and name. The per-employee file log records both the employee code and the name on the email OTP verified line. This note does not authorize deployment.

Upload this file to ChatGPT. Then ask it to write the Login Steps user manual. Tell it to use only this file, to keep Anmol Industries language, and not to add screens, buttons, password rules, or messages that are not written here.

Suggested instruction:

> Use only the attached login source. Write a short Login Steps user manual for Anmol Industries employees. Short sentences. No employee names, no server names, no email addresses. Use the exact button names and messages. Say "all employees who have not signed in yet". Do not say "IT team members". If a fact is not in the source, leave it out.

---

## 1. Words to use

| Say this | Not this |
| :--- | :--- |
| All employees who have not signed in yet | IT team members |
| Employee code | Login id, except where the field label says LOGIN ID / EMP CODE |
| First Time Login | Verify Identity & Update Contact |
| The password you chose | Temporary password, shared password, old password |
| IT Helpdesk | Database, hash, server |
| IT Support | HR sync job, stored procedure |

The portal name on the consent notice is Anmol One Technology Portal. The sign-in page shows the company name. On the page that was checked, that name was Anmol Industries Limited.

---

## 2. Who this is for

**Everyday sign-in.** An employee who already chose a password.

**First visit.** All employees who have not signed in yet. They type the employee code in both boxes. The First Time Login screen opens next. They confirm joining details, receive a one-time password on the mobile they enter, and then choose a password. That employee code works as the password only for this first visit. After Save & Login, later visits use the password they chose.

---

## 3. Sign-in screen

The page shows one screen at a time.

**Fields**

- LOGIN ID / EMP CODE. Placeholder: AHO__
- Password. Placeholder: Enter your Password

**Hint under the password box**

All employees who have not signed in yet: use your employee code as both the login id and the password. The first-time screen opens next.

**Actions**

- Login
- Forgot Password?

### An employee who already chose a password

1. Type the employee code in LOGIN ID / EMP CODE.
2. Type the password they chose earlier.
3. Click Login.

The portal opens. A wrong code or password shows: Unknown user or password.

### All employees who have not signed in yet

1. Type the employee code in LOGIN ID / EMP CODE.
2. Type the same employee code in Password.
3. Click Login.

Success message: Employee code accepted. Confirm your joining details to continue.

The First Time Login screen opens. The employee code is already filled and cannot be edited. The person's name appears with a check mark.

Anything other than the employee code in the password box shows: Unknown user or password. The employee code is no longer the password after they save their own.

On 15 December 2026 the first two screens were opened for one employee who had not signed in yet. The check stopped on First Time Login. Manager, date of joining, mobile, email, the one-time password, and the new password were not entered. Do not describe that check as a completed sign-in, and do not print the employee code or the name.

---

## 4. First Time Login

**Heading:** First Time Login

**Note:** To update your mobile/email, please verify your internal HR details.

**Fields, in order**

1. Your Employee Code. On a first visit this is already filled, locked, and the name is shown. If the person opened this screen from Account Setup / Recovery, the box can be edited. It starts with the employee code they typed there, if they typed one. Leaving the box looks up the name:
   - Active employee: a check mark and the name.
   - Inactive employee: ✖ Account is Inactive. Contact HR.
   - Unknown code: ✖ Employee Code not found.
2. Your Reporting Manager Code. Placeholder: Your Reporting Manager Code (e.g. AHO___). Leaving the box looks up the manager:
   - Active employee: a check mark and the manager's name.
   - Not found or inactive: ✖ Manager Code not found or inactive.
3. Date of Joining (YYYY-MM-DD). A date picker. It must match the joining date on the HR record.
4. New Contact Details. New 10-digit Mobile No is required. New Email Address is optional.
5. Consent tick box. The wording is: I explicitly consent to the collection, storage, and processing of my personal mobile number and email address for the purpose of system authentication and official communications in compliance with the DPDP Act.

**Actions:** Update & Send OTP. Cancel returns to the sign-in screen and does not open the portal.

**What Update & Send OTP checks**

- Consent not ticked: DPDP Compliance: You must provide explicit consent to store your personal contact data before proceeding.
- On a first visit, the employee code must stay the one just entered. Otherwise: This first-time setup stays on the employee code you just entered.
- Unknown employee code: Employee Code not found. If you recently joined, please allow 24-48 hours for HR data to sync.
- Inactive employee: This account is currently marked as Inactive. Please contact IT Helpdesk.
- Manager code does not match the HR record: Manager Code mismatch. If your manager recently changed, your HR record may be outdated. Please contact IT Support.
- Joining date does not match: Identity verification failed. Date of Joining mismatch.

When these pass, the new mobile and email are saved. A 6-digit one-time password is sent by SMS to the new mobile. It lasts 10 minutes. If an email was entered, a consent notice is also sent to that email.

---

## 5. Verify Identity

**Heading:** Verify Identity

**Message:** Identity confirmed. OTP sent to your new mobile ending in , then the last digits of the new mobile.

**Field:** Enter 6-digit OTP

**Actions:** Verify OTP. Cancel returns to the sign-in screen.

- A correct code opens Set New Password.
- A wrong code: Invalid OTP entered. Try again.
- Older than 10 minutes: OTP has expired. Please request a new one. The person returns to Account Setup / Recovery and requests the code again.
- If the browser session is gone: Session expired. Please start over.

---

## 6. Set New Password

**Heading:** Set New Password

**Note:** Use a password that is not your employee code.

**Fields:** New Password. Confirm Password.

**Action:** Save & Login

- The two boxes must match. Otherwise: Passwords do not match.
- The new password must not be the employee code. Otherwise: Choose a password that is not your employee code.
- If the session is gone: Session expired. Please restart the process. The sign-in screen returns.

Those are the only password rules on this page. Do not add a length rule, a special-character rule, or an expiry rule.

On success the portal opens with the new password. The next visit uses the employee code and that password.

---

## 7. Forgot Password

This path is for an employee who already has a mobile number on the HR record.

1. On the sign-in screen, click Forgot Password?
2. Heading: Account Setup / Recovery. Text: Enter your Employee Code to receive an OTP.
3. Enter the employee code and click Send OTP. Back returns to sign-in.
4. The one-time password goes to the mobile already stored, and to the stored email when one exists. Message: OTP sent successfully to mobile ending in , then the last digits.
5. Verify OTP, then Set New Password, using the same rules as sections 5 and 6.

On Account Setup / Recovery there is a small red link, First Time Login. It opens the First Time Login screen so the person can confirm the manager and the joining date and enter a new mobile and email before the one-time password. On that route the employee code box can be edited.

---

## 8. What to tell the reader

- All employees who have not signed in yet use the employee code in both boxes.
- Keep the employee code, the manager code, and the joining date as they are on the HR record.
- Tick the consent box before Update & Send OTP.
- Do not share the one-time password. It expires in 10 minutes.
- Choose a password that is not the employee code, and use that password on the next visit.
- Cancel on First Time Login or Verify Identity returns to sign-in. The portal stays closed.
- An inactive account is for IT Helpdesk. A manager code that no longer matches the HR record is for IT Support.

---

## 9. Do not invent these

- The words "IT team members" as the people this first visit is for.
- An old, shared, or temporary password that still opens the portal for an employee who has not signed in yet.
- The employee code remaining the password after Save & Login.
- Extra password rules: length, capital letters, numbers, special characters, or expiry.
- A completed sign-in from the 15 December 2026 check. That check stopped on First Time Login.
- Employee names, employee codes from testing, server names, mailbox addresses, or anything from Web.config.
