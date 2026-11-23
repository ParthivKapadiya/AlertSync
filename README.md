# AlertSync

Smart Reminder and Digital Asset Management System.

Course: CE545 — Enterprise Computing Through .NET Frameworks  
University: RK University  
Team: Parthiv Kapadiya, Krish Raiyani, Nandish Dholariya

AlertSync is an ASP.NET Core MVC app. Each person registers, signs in, and works only with their own reminders, notifications, family members, and documents.

## What it does

- Register, sign in, sign out, change password, and reset a password on this device
- Create, edit, complete, and delete reminders. Pending and Overdue are calculated, not stored
- Calendar events for the signed-in user's reminders
- Categories and notification settings saved in SQLite
- A background service that creates one notification per reminder alert, plus SignalR for an open browser
- Private document upload, download, and delete. Files stay in `App_Data/files`, outside `wwwroot`
- Tests for ownership, overdue calculation, upload rules, and duplicate alerts

## Prerequisites

- .NET SDK 9

## Run locally

```bash
cd AlertSync
dotnet test
dotnet run --project src/AlertSync.Web --launch-profile http
```

Open http://localhost:5182.
- **Viva Demo Login:** `demo@alertsync.com` / `Password123` (pre-seeded on empty database)
- Or click **Create an account** to register an isolated new account.
- The SQLite file is created at `src/AlertSync.Web/App_Data/alertsync.db`. It is not committed.
- Detailed documentation and viva checklist: see [`docs/FINAL_SUBMISSION.md`](docs/FINAL_SUBMISSION.md).

## Deploy

Publish a folder:

```bash
cd AlertSync
dotnet publish src/AlertSync.Web -c Release -o ./publish
ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=http://0.0.0.0:8080 dotnet ./publish/AlertSync.Web.dll
```

Or build the container from this folder:

```bash
docker build -t alertsync .
docker run --rm -p 8080:8080 -v alertsync-data:/app/App_Data alertsync
```

The app listens on port 8080 inside the container. `GET /health` returns `{ "status": "ok" }`. Keep the `App_Data` volume so the database, uploaded files, and data-protection keys survive a restart.

Set `ConnectionStrings__DefaultConnection` if the database should live somewhere other than `App_Data/alertsync.db`.
