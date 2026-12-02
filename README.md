# Cahoot Sign-In (Windows desktop app)

A small Windows desktop app that opens a branded Cahoot sign-in page and, for activated accounts, a metrics dashboard.

## Running it

Download `CahootSignIn.exe` and double-click it. It runs on Windows 10/11 with nothing to install (it uses the .NET Framework built into Windows).

The exe isn't code-signed yet, so Windows SmartScreen may show "Windows protected your PC" the first time. Click **More info → Run anyway**.

## How it works

**Sign-in page**
- Shows the Cahoot logo and an "Activation required" notice telling users to reach out to their Cahoot Account Manager.
- Only activated accounts can sign in. Currently that is `rjuwono@cahoot.ai` (demo password `123456`).
- Any other email shows "This account has not been activated…", and a wrong password for an activated account shows "Incorrect password."

**Dashboard (after sign-in)**
- Cahoot logo, the signed-in email and a **Sign out** button.
- Orders Summary, Shipped by Partners, Your Recent Holidays, Seller Violations, Failed Labels and Shipment Insights.
- The figures are static sample data stored in the app; they are not pulled from Cahoot's live data yet.

## Files

| File | What it is |
|---|---|
| `CahootSignIn.exe` | Ready-to-run build |
| `CahootSignIn.cs` | App entry point, sign-in page, activated accounts and their dashboard numbers |
| `Dashboard.cs` | Dashboard layout and drawing |
| `logo.png` | Cahoot logo (embedded in the exe) |
| `app.ico` | App icon (chain-link mark) |
| `build.bat` | Rebuilds the exe on Windows |

## Activating another account

In `CahootSignIn.cs`, add the email and the SHA-256 hash of the password to the `Activated` list (and optionally its numbers to `Data`), then run `build.bat`.

To get a password's SHA-256 hash in PowerShell:

```powershell
$s = "the-password"; -join ([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($s)) | % { $_.ToString("x2") })
```

## Building

On Windows, run `build.bat`. It uses the C# compiler that ships with the .NET Framework, so no extra install is needed.

## Notes for review

- The sign-in check happens entirely inside the app (passwords are stored as SHA-256 hashes, not plain text). This is fine for a demo but is not real authentication; production use should check accounts against a Cahoot server.
- `123456` is a demo password and should be changed before wider use.
