# AlertSync — Final Examination Submission Report

**Course:** CE545 Enterprise Computing Through .NET Frameworks  
**University:** RK University  
**Project:** AlertSync — Smart Reminder and Digital Asset Management System  
**Framework:** .NET 9 (ASP.NET Core MVC)  
**Database:** SQLite via Entity Framework Core 9  
**Team:**  
- **Parthiv Kapadiya** (Team Lead / Developer)
- **Krish Raiyani** (Developer)
- **Nandish Dholariya** (Tester)

---

## 1. Executive Summary & Verification Verdict

AlertSync is **100% submission-ready** for final examination and viva evaluation. All features from TCIE-2 through the final specification are fully implemented, verified, and backed by automated unit tests.

### Status Matrix

| Area | Requirement | Status | Verification Evidence |
| :--- | :--- | :--- | :--- |
| **Authentication** | ASP.NET Identity (Register, Login, Change Password, Reset Password) | Completed | `AccountController`, `ProfileController`, SQLite hashed passwords |
| **User Isolation** | Strict data ownership per `UserId` across all tables | Completed | `UserRecords`, `ScreenReader`, `Ownership.CanAccess` |
| **Reminder Management** | CRUD, 6 advance lead times, recurrences, dynamic Overdue/Pending | Completed | `RemindersController`, `ReminderStatus`, `AlertSchedule` |
| **Calendar** | Month, week, day views rendering user events | Completed | `CalendarController`, FullCalendar integration |
| **Category System** | Per-user custom categories, cascade protection | Completed | `CategoriesController`, `DeleteBehavior.Restrict` |
| **Background Alerts** | `IHostedService` worker querying due alerts every 15s | Completed | `ReminderAlertWorker`, idempotent `ProcessedAt` |
| **Live Notifications** | Real-time push to open browsers | Completed | `NotificationHub`, SignalR JS client |
| **Document Locker** | Private file upload, download, and delete outside `wwwroot` | Completed | `DocumentStore`, `UploadRules`, path traversal safety |
| **Family Management** | Associate family members with documents, delete restrictions | Completed | `FamilyController`, `FamilyMemberConfiguration` |
| **Database Design** | Normalized schema, foreign keys, unique indexes, WAL mode | Completed | `AlertSyncDbContext`, `Help/Database` live schema view |
| **Automated Tests** | xUnit unit & integration rule tests | Completed | 32/32 tests passing with 0 warnings/errors |

---

## 2. Answers to Specific Technical Evaluation Points

### 1. Reminder Scheduling: Advance Timings & Monthly Calculation
All 6 advance timings from the requirement are fully implemented in `ReminderLeadTime`:
- **30 minutes before** (`30` minutes)
- **1 hour before** (`60` minutes)
- **1 day before** (`1,440` minutes)
- **3 days before** (`4,320` minutes)
- **1 week before** (`10,080` minutes)
- **1 month before** (`43,200` minutes = standard 30-day billing/advance cycle)

`AlertSchedule.NotifyAt` calculates the exact trigger timestamp in UTC: `dueUtc.AddMinutes(-(int)leadTime)`. Tested and verified via xUnit parameterized tests.

### 2. Notification Reliability & Restart Deduplication
Duplicates are prevented across application restarts at three distinct levels:
1. **Query Filter:** The worker only fetches rows where `ProcessedAt == null && NotifyAt <= utcNow`. Once executed, `ProcessedAt` is persisted to SQLite.
2. **Idempotency Guard:** `UserNotifications.AnyAsync(item => item.ReminderAlertId == alert.Id)` checks whether an inbox item already exists for that alert.
3. **Database Unique Constraint:** `ReminderAlertId` in table `UserNotifications` has an enforced unique index (`builder.HasIndex(notification => notification.ReminderAlertId).IsUnique();`). Any concurrent duplicate is rejected at the database engine level.

### 3. Document Security & Access Isolation
- Documents are saved outside the public web root in `App_Data/files/{userId}/{guid}.{extension}`.
- Downloads are routed through `DocumentsController.Download(int id)`:
  - `UserRecords.OpenDocumentAsync(int id)` queries by both primary key AND active user identifier: `item.Id == id && item.UserId == UserId`.
  - An attacker changing the `id` in the URL receives an immediate HTTP 404.
  - `DocumentStore` validates that resolved file paths strictly start within the private storage root directory to prevent directory traversal attacks (`../`).

### 4. Family Member Association & Cascade Safety
- Documents optionally belong to a `FamilyMemberId`. Personal documents store `NULL`.
- A family member with attached documents cannot be deleted until documents are moved or deleted (`DeleteBehavior.Restrict`).
- Family member cards link directly to filtered documents via `/Documents?member={name}`.

### 5. Password Reset Flow
- Uses ASP.NET Core Identity's secure token generation (`GeneratePasswordResetTokenAsync`).
- Because college demonstration environments do not assume external SMTP relay configuration, the reset token is safely forwarded to the on-device verification view (`ResetPassword(email, token)`), validating cryptographically before password hashing.

### 6. Database Persistence & Deployment
- Database is stored at `App_Data/alertsync.db` using SQLite Write-Ahead Logging (`PRAGMA journal_mode=WAL;`).
- In Docker, `VOLUME ["/app/App_Data"]` ensures that the SQLite database, private uploaded documents, and ASP.NET Data Protection keys survive container restarts.
- Auto-migrations run on startup (`db.Database.Migrate()`).

---

## 3. Quick Viva & Demonstration Guide

### Pre-seeded Demo Credentials (for Fresh Setup)
When running on an empty database, AlertSync automatically seeds an initial demo account:
- **Email:** `demo@alertsync.com`
- **Password:** `Password123`

You can also click **"Create an account"** to register an isolated new account and demonstrate data isolation.

### Step-by-Step Viva Walkthrough

1. **Start the Application:**
   ```bash
   dotnet test
   dotnet run --project src/AlertSync.Web --launch-profile http
   ```
   Open `http://localhost:5182`.

2. **Demonstrate Login & Registration:**
   - Log in with `demo@alertsync.com` / `Password123`.
   - Notice the purple-and-white unified theme, sidebar navigation, and user initials avatar.

3. **Demonstrate Dashboard & Task Calculations:**
   - Notice the summary cards: Total Reminders, Pending, Completed, Overdue, Documents.
   - Point out that **Overdue** and **Pending** are dynamically calculated from `DueAt` vs current local time, never redundantly stored in the database.

4. **Demonstrate Reminder CRUD & Calendar:**
   - Click **Add Reminder** (`/Reminders/Create`). Choose category, priority, due date/time, and one of the 6 lead times.
   - Open **Calendar** (`/Calendar`). Show Month, Week, and Day views. Click an event to open its Details.
   - Click **Mark Completed** to demonstrate status update and recurrence progression.

5. **Demonstrate Document Locker:**
   - Navigate to **Document Locker** (`/Documents`).
   - Upload a sample PDF or PNG (up to 5 MB).
   - Filter by family member or type.
   - Download the document to verify private streaming outside `wwwroot`.

6. **Demonstrate Database Design Screen (In-App Viva Tool):**
   - Click **Help & About** → **Database Design** (`/Help/Database`).
   - Show the dynamic schema reflection generated directly from the EF Core model: tables, primary keys, foreign keys, indexes, delete cascade rules, and the complete CRUD matrix.

---

## 4. Test Suite Summary

Run automated tests anytime using:
```bash
dotnet test
```

All **32 tests** pass cleanly with **0 warnings and 0 errors**.
