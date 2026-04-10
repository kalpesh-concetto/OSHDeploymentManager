# DNN Multi-Site IIS Deployment Manager

A Windows Forms (.NET 8) desktop application that automates DNN (DotNetNuke)
deployment to up to 5 (or more) IIS-hosted web applications from a single UI.

---

## Features

- Visual list of all 5 web apps with editable paths, app pools & connection strings
- Browse and select DNN `.zip` package
- Per-app enable/disable checkbox — skip any app from a deployment run
- Add / Remove apps dynamically
- Per-deployment automatic backup of existing site folder
- web.config `SiteSqlServer` connection string auto-patch per app
- IIS App Pool stop → deploy → permissions → start (fully automated)
- Real-time color-coded deployment log (green = OK, red = error)
- Progress bar tracking per-app deployment step

---

## Requirements

| Requirement | Detail |
|---|---|
| OS | Windows 10/11 or Windows Server 2016+ |
| .NET | .NET 8 SDK (Windows) |
| IIS | IIS with `appcmd.exe` available |
| Permissions | Run as Administrator (required for IIS & icacls) |
| DNN Package | Built `.zip` from your build pipeline |

---

## Build & Run

```bash
# Clone / place files in a folder
cd DNNDeployManager

# Build
dotnet build -c Release

# Run (must be Administrator)
dotnet run
# or run the compiled EXE directly as Administrator
```

---

## How to Use

1. **Browse** — select your DNN `.zip` package
2. **Edit** the grid — update site paths, app pools, connection strings per app
3. **Check/uncheck** apps you want included in this deployment
4. **Click Deploy All** — the app will:
   - Stop each app pool
   - Back up the existing site folder
   - Extract the new package
   - Patch `web.config` with the correct connection string
   - Set `IIS AppPool\AppPoolName` Modify permissions
   - Restart the app pool
5. **Watch the log** for green (success) or red (error) per app

---

## Customizing Web Apps

Edit the `LoadDefaultApps()` method in `DNNDeployManager.cs` to set your
default 5 app configurations, or use the **+ Add App** button at runtime.

```csharp
new WebAppConfig {
    Name        = "MyPortal",
    SitePath    = @"C:\inetpub\myportal",
    AppPoolName = "MyPortal",
    ConnectionString = "Server=SQLSERVER;Database=DNN_MyPortal;User Id=sa;Password=secret;"
}
```

---

## Notes

- `Microsoft.Web.Administration.dll` is referenced directly from IIS — no NuGet needed
- Backup folders are created as `AppName_backup_YYYYMMDD_HHmmss` beside the site root
- The app stops app pools using `appcmd.exe` — ensure IIS Management Tools are installed
- For Azure App Services, replace the IIS steps with `AzureRmWebAppDeployment` tasks in your pipeline instead
