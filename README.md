# Cahoot Merchant Dashboard (Windows desktop app)

A Windows desktop app that lets Cahoot clients view their fulfillment metrics. Clients sign in with an activated account and land on a merchant dashboard showing their orders, partner shipments, failed labels, seller violations and shipment insights.

## Screenshots

**Sign-in page**: only activated client accounts can sign in.

![Cahoot sign-in page](screenshots/sign-in.png)

**Merchant dashboard**: the client's fulfillment metrics after signing in.

![Cahoot merchant dashboard](screenshots/dashboard.png)

## Running it

Download `CahootSignIn.exe` and double-click it. It runs on Windows 10/11 with nothing to install (it uses the .NET Framework built into Windows).

The exe isn't code-signed yet, so Windows SmartScreen may show "Windows protected your PC" the first time. Click **More info → Run anyway**.

## The merchant dashboard

After signing in, the client sees their fulfillment metrics:

- **Orders Summary (today):** labels ready, processing, shipped
- **Shipped by Partners:** yesterday and the last 7 days
- **Your Recent Holidays**
- **Seller Violations:** today, yesterday and 30 days (e.g. shipped in Amazon Seller Central)
- **Failed Labels:** the client's own and partner orders, today and the last 7 days
- **Shipment Insights:** orders not yet shipped, labels printed late, returns, late origin scans, carrier exceptions and missed SLAs, eligible orders shipped outside Cahoot, and package scan weight/dimension mismatches

The header shows the Cahoot logo, the signed-in client's email and a **Sign out** button. Non-zero metrics are highlighted in blue.

The figures are currently sample data stored in the app for the demo account; they are not yet pulled from Cahoot's live fulfillment data.

## Client access

Access is limited to activated client accounts. The sign-in page tells clients that their account must be activated and that they should reach out to their Cahoot Account Manager to request it.

- Activated demo account: `rjuwono@cahoot.ai` (demo password `123456`)
- Any other email shows "This account has not been activated…"; a wrong password shows "Incorrect password."

## Files

| File | What it is |
|---|---|
| `CahootSignIn.exe` | Ready-to-run build |
| `CahootSignIn.cs` | App entry point, client sign-in, activated accounts and each account's metrics |
| `Dashboard.cs` | Merchant dashboard layout and drawing |
| `logo.png` | Cahoot logo (embedded in the exe) |
| `app.ico` | App icon (chain-link mark) |
| `build.bat` | Rebuilds the exe on Windows |

## Activating a client and adding their metrics

In `CahootSignIn.cs`:

1. Add the client's email and the SHA-256 hash of their password to the `Activated` list.
2. Add their metrics to the `Data` list (same email as the key).
3. Run `build.bat`.

To get a password's SHA-256 hash in PowerShell:

```powershell
$s = "the-password"; -join ([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($s)) | % { $_.ToString("x2") })
```

## Building

On Windows, run `build.bat`. It uses the C# compiler that ships with the .NET Framework, so no extra install is needed.

## Notes for review

- Metrics are static per account inside the app. The natural next step is loading each client's metrics from Cahoot's systems at sign-in.
- The sign-in check happens entirely inside the app (passwords are stored as SHA-256 hashes, not plain text). This is fine for a demo but is not real authentication; production use should check accounts against a Cahoot server.
- `123456` is a demo password and should be changed before wider use.
