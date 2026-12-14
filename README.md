# Weekly Outlook Agenda

A small Windows 11 tray app for Outlook, built with .NET 10 and Windows Forms.

- Shows the current **Monday-Sunday** week, every day from **8:00 AM until 8:30 AM**, in the Windows local time zone.
- Refreshes from the classic Outlook profile every time the agenda opens; **Refresh** fetches again on demand.
- Lists appointments from calendar folders in the Outlook profile, including recurring occurrences, all-day and multi-day events. Cancelled meetings are excluded.
- **Dismiss for today**, **Escape**, or the window's **X** hides it until the next morning. Dismissal survives restarting the app.
- Keeps running in the system tray when hidden. Right-click the tray icon to reopen, configure startup, or exit.
- Can open on demand outside the morning window; that manual view stays open until dismissed. During the morning window, even a manually reopened view hides at 8:30.
- Clears stale appointments while refreshing and reports Outlook/profile errors instead of showing an incomplete or deceptively empty list.

The app must be running and Windows must be awake and signed in. Launching/resuming between 8:00 and 8:30 catches up immediately. Resuming after 8:30 does not show a missed morning window. It does not wake your computer or operate before Windows sign-in. The timer checks the local clock every second.

## Get the app

Download the portable Windows x64 ZIP from [Releases](https://github.com/sliuwrk/weekly-outlook-agenda/releases/latest), extract it to a permanent folder, and run **Agenda.App.exe**. No .NET installation is required for this download. Configure classic Outlook as described below before loading real appointments. Windows startup is opt-in in Options.

## Outlook setup

This app reads calendars through classic Outlook's local COM automation interface. It does not use Microsoft Graph, so there is no app registration, Graph permission, or app-specific sign-in.

1. Make sure **classic Outlook for Windows** is installed.
2. Open classic Outlook once and finish adding/signing in to your work mailbox. Confirm its calendar is available.
3. Run Weekly Outlook Agenda. The app reads the configured classic Outlook profile when you show the agenda. If it has to start classic Outlook to access the profile, it closes only the instance it started; an Outlook session you already had open is left running.
4. In **Options**, optionally select **Start automatically when I sign in to Windows**.

You can keep using new Outlook for normal email and calendar use. New Outlook itself does not provide the COM interface this app needs; the classic Outlook desktop app and its configured profile must remain installed.

### Scope and privacy

- Reads the default calendar in each Outlook profile store and nested calendar folders exposed by classic Outlook. Calendars not available to the profile are not accessed.
- The app reads appointment subjects, start/end times, all-day status, and locations so it can display the agenda. It does not read email, attachments, or appointment bodies, and it does not modify calendars.
- Access is limited to calendars already available in classic Outlook. Shared calendars need to be added to that profile first. Calendar data is not written to disk.
- Week boundaries are Monday 00:00 through the following Monday 00:00, using each boundary's local UTC offset (including DST changes).
- Only the dismissal date is stored in `%LOCALAPPDATA%\WeeklyOutlookAgenda\settings.json`. No token or password is stored by this app.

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

Tests cover the exact display boundaries, daily dismissal/restart, wake-up behavior, weekends, DST week ranges, calendar settings, and stale-data clearing in the actual Windows Forms view. They use synthetic data, not your account.

## Troubleshooting

- **No window after startup:** outside 8:00-8:30 the app normally stays in the tray. Check Windows' hidden tray icons and use **Show this week**.
- **Classic Outlook is not installed:** install classic Outlook for Windows; new Outlook alone is not sufficient.
- **Could not read the calendar:** open classic Outlook and complete any mailbox/profile setup or sign-in prompts, then choose Refresh.
- **A calendar is missing:** add it to the classic Outlook profile and confirm it is available in Outlook before refreshing.
- **Changed publish location:** run the new executable, open Options, and save with startup checked to update the startup path.
- **Remove the app:** uncheck Windows startup in Options, exit via the tray, remove the published folder, and optionally remove `%LOCALAPPDATA%\WeeklyOutlookAgenda` to erase the saved dismissal date.

References: [Outlook object model reference](https://learn.microsoft.com/en-us/office/vba/api/overview/outlook).
