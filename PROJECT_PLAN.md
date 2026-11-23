# AlertSync project plan

The final submission uses the TCIE-2 layout and schema, with real accounts and saved rows.

## Done for TCIE-2

- ASP.NET Core MVC on .NET 9, SQLite, Entity Framework Core migration
- Shared purple-and-white dashboard layout and a separate sign-in layout
- Connected screens for reminders, calendar, documents, family, profile, settings, and help
- Normalized tables, keys, delete rules, and a CRUD plan
- Sample data only on the screens, so the layout can be reviewed without pretending rows were saved

## Final submission (All Completed & Verified)

1. **ASP.NET Core Identity:** Register, login, forgot password, change password (with SQLite password hashing and token validation).
2. **User Data Ownership:** Reminders, categories, family members, and preferences saved for the authenticated user only.
3. **Calendar Integration:** Calendar events rendered dynamically from the signed-in user's reminders across month, week, and day views.
4. **Background Alert Worker:** `IHostedService` queries due alerts every 15s and idempotently creates notifications with zero duplicates.
5. **Real-time SignalR:** Open browsers receive instant notification toast updates without polling.
6. **Secure Document Locker:** Private upload, streaming download, and deletion outside `wwwroot` with path traversal prevention.
7. **Automated Test Suite:** 32 passing unit and rule tests verifying ownership, overdue calculations, 6 advance lead times, recurrences, and upload validations.

Refer to [`docs/FINAL_SUBMISSION.md`](docs/FINAL_SUBMISSION.md) for the complete viva presentation guide.

The screen layout from TCIE-2 stays. The same forms and lists now read and write SQLite.
