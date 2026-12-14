# Weekly Outlook Agenda

A small Windows 11 tray app for **new Outlook**, built with .NET 10 and Windows Forms.

- Shows the current **Monday-Sunday** week, every day from **8:00 AM until 8:30 AM**, in the Windows local time zone.
- Refreshes from Microsoft Graph every time the agenda opens; **Refresh** fetches again on demand.
- Lists appointments across the signed-in Microsoft mailbox's calendars, including recurring occurrences, exceptions, all-day and multi-day events. Cancelled events are excluded.
- **Dismiss for today**, **Escape**, or the window's **X** hides it until the next morning. Dismissal survives restarting the app.
- Keeps running in the system tray when hidden. Right-click the tray icon to reopen, connect an account, configure startup, or exit.
- Can open on demand outside the morning window; that manual view stays open until dismissed. During the morning window, even a manually reopened view hides at 8:30.
- Clears stale appointments while refreshing and shows explicit connection/permission errors instead of an incomplete or deceptively empty list.

The app must be running and Windows must be awake and signed in. Launching/resuming between 8:00 and 8:30 catches up immediately. Resuming after 8:30 does not show a missed morning window. It does not wake your computer or operate before Windows sign-in. The timer checks the local clock every second.

## Get the app

Download the portable Windows x64 ZIP from [Releases](https://github.com/sliuwrk/weekly-outlook-agenda/releases/latest), extract it to a permanent folder, and run **Agenda.App.exe**. No .NET installation is required for this download. Complete the Microsoft connection below before real appointments can load. Windows startup is opt-in in Setup.

## Microsoft connection (one-time setup)

**New Outlook does not expose classic Outlook's COM automation interface.** This app reads the underlying Outlook.com or Microsoft 365 mailbox through Microsoft Graph, independently of whether Outlook itself is open.

You need your own **Microsoft Entra app registration**. The repository does not include a shared application ID, credentials, or a client secret. For work accounts, your IT administrator may need to create the registration or approve delegated access.

1. Open [Microsoft Entra app registrations](https://entra.microsoft.com/#view/Microsoft_AAD_RegisteredApps/ApplicationsListBlade). Choose **New registration**.
2. Name it **Weekly Outlook Agenda**. For just your organization, choose single tenant and use its directory tenant ID in the app. For a registration supporting both work and personal Outlook.com accounts, choose **Accounts in any organizational directory and personal Microsoft accounts** and use `common`.
3. Under **Authentication**, add the **Mobile and desktop applications** platform and the redirect URI **`http://localhost`** (not a web platform). This is a public desktop client using MSAL's system-browser authorization-code flow with PKCE. Do not create a client secret.
4. Under **API permissions**, add **Microsoft Graph > Delegated permissions > `Calendars.ReadBasic`**. Remove any unused default `User.Read` permission. The app only requests calendar basics; it never reads email, attachments, or appointment bodies and cannot modify calendars.
5. Copy the **Application (client) ID** from Overview. For single-tenant registrations, also copy the **Directory (tenant) ID**.
6. Launch the app. In **Setup**, enter those IDs (or `common` for a multi-tenant registration). Optionally select **Start automatically when I sign in to Windows**, then **Save**.
7. Choose **Sign in / switch account**. Complete Microsoft sign-in and calendar consent in your browser using the same Microsoft account you use in new Outlook. If prompted for administrator approval, follow your organization's approval process.

Automatic morning refresh uses the encrypted token cache and **never opens a sign-in browser by itself**. If the session expires or consent changes, the agenda asks you to sign in again.

### Scope and privacy

- One Microsoft account at a time. **Sign in / switch account** replaces the selected account.
- Reads all calendars returned by Graph for that mailbox, not just calendars checked/visible in Outlook.
- Gmail, iCloud, local PST calendars, and other non-Microsoft accounts added to new Outlook are not accessible through this connection. Shared/delegated mailbox access is not requested; if Graph lists a calendar you cannot read, the app reports the failure rather than silently omitting it.
- Week boundaries are Monday 00:00 through the following Monday 00:00, using each boundary's local UTC offset (including DST changes).
- No appointment data is written to disk. Settings and the Windows-user-encrypted MSAL token cache live in `%LOCALAPPDATA%\WeeklyOutlookAgenda`. Tokens/passwords are never stored in the repository or plaintext settings.
- Sign-in uses Microsoft's public cloud (`login.microsoftonline.com` and `graph.microsoft.com`), not sovereign/government-cloud endpoints.

## Build, test, and run

Requires Windows 11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet test WeeklyOutlookAgenda.slnx -c Release
dotnet run --project src\Agenda.App
```

Offline UI preview with clearly marked sample appointments (does not contact Microsoft, change settings, or enable startup):

```powershell
dotnet run --project src\Agenda.App -- --demo
```

Publish a standalone x64 app; no .NET installation is required on its destination machine:

```powershell
dotnet publish src\Agenda.App\Agenda.App.csproj -c Release -r win-x64 --self-contained true -o artifacts\win-x64
.\artifacts\win-x64\Agenda.App.exe
```

For ARM64 Windows, substitute `win-arm64` for both `win-x64` values. Keep the **whole published folder**, not just the executable. Place it somewhere permanent before enabling Windows startup. Startup uses a per-user `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` entry and requires no administrator privileges.

GitHub Actions builds, runs the tests, and uploads a self-contained Windows x64 ZIP artifact on each push. Download it from **Actions > Build and test > Artifacts** in this private repository. The executable is not code-signed; Windows may show a security prompt for downloaded builds.

Tests cover the exact display boundaries, daily dismissal/restart, wake-up behavior, weekends, DST week ranges, paginated calendars/occurrences, cancellation, failed requests, invalid responses, and stale-data clearing in the actual Windows Forms view. They use synthetic calendars, not your account.

## Troubleshooting

- **No window after startup:** outside 8:00-8:30 the app normally stays in the tray. Check Windows' hidden tray icons and use **Show this week**.
- **Invalid client / redirect mismatch:** check the app ID, supported account types, tenant, desktop platform, and exact `http://localhost` redirect.
- **Access denied / consent required:** confirm delegated `Calendars.ReadBasic`, sign in again, and consult your Microsoft 365 administrator if necessary.
- **Rate limited / offline:** the current refresh fails visibly. Wait, then choose Refresh; the next opening also fetches afresh.
- **Changed publish location:** run the new executable, open Setup, and save with startup checked to update the startup path.
- **Remove the app:** uncheck Windows startup in Setup, exit via the tray, remove the published folder, and optionally remove `%LOCALAPPDATA%\WeeklyOutlookAgenda` to erase the local token cache/settings. Revoke consent in your Microsoft account or organization's app management if desired.

References: [Graph calendar views](https://learn.microsoft.com/en-us/graph/api/calendar-list-calendarview?view=graph-rest-1.0), [MSAL desktop sign-in](https://learn.microsoft.com/en-us/entra/msal/dotnet/acquiring-tokens/desktop-mobile/acquiring-tokens-interactively).
