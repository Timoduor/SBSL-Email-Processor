# SBSL Email Files Processor

A background service + web UI that continuously reads email attachments, validates them, stores metadata in PostgreSQL, and uploads approved files to an SFTP server.

## What this project does (in depth)

### 1) Download attachments from email
- Connects to an IMAP inbox (currently supports Microsoft 365 OAuth via IMAP).
- Searches for new/unseen messages and downloads all attachments.
- Stores attachments to disk in an organized folder structure (`attachments/{sender}/...`).
- Persists metadata in a PostgreSQL database for tracking and auditing.

### 2) Validate attachment content
- Runs validation rules (via `ValidationManager`) to determine whether each attachment is valid.
- Marks attachments as valid/invalid in the database.
- Moves valid files into a `Validated` folder (configurable).

### 3) Notify on invalid files
- Sends an email notification for invalid attachments using SMTP.
- Marks notifications as sent to prevent duplicates.

### 4) Upload valid files to SFTP
- Uploads validated files to a configured SFTP server.
- Records upload state in the database so files are not re-uploaded.

### 5) Web UI + monitoring
- Razor Pages UI to browse downloaded files (`/DownloadedFiles`).
- Background job dashboard (`/background-jobs-dashboard`) powered by TickerQ.
- Health check endpoint (`/health`).
- Designed to run as a Windows Service or as a normal ASP.NET Core web app.

## Key components (architecture)

- **Core**: business logic, including email processing, attachment management, validation, and notifications.
- **Infrastructure**: SFTP upload logic, configuration binding, helpers.
- **Data**: EF Core models, migrations, and a `Configurations` table that stores runtime settings.
- **TickerQ**: background job scheduler that runs periodic processing (e.g., checking email every minute).

## Prerequisites

- .NET 9.0 SDK
- PostgreSQL 17
- Visual Studio 2022 or later / Visual Studio Code
- SFTP Server
- SMTP Server (for notification emails)
- (Tested only on Windows 11)

## Getting started

1. Update configuration files:
   - `appsettings.json`, `appsettings.Development.json`, or `appsetting.Production.json`
   - Set `ConnectionStrings:DefaultConnection` to point to your PostgreSQL database.
   - Configure `FilePaths` (attachments root + validated folder).
   - Configure `SftpConfiguration` (host, port, credentials, remote path).

2. Run database migrations:

```bash
dotnet ef database update
```

3. Run the app:

```bash
dotnet run
```

4. Access the app:
- UI: `https://localhost:<port>/DownloadedFiles`
- Health: `https://localhost:<port>/health`
- Background jobs dashboard: `https://localhost:<port>/background-jobs-dashboard`

## Configuration (database-driven)

On first run, the app seeds default configuration values into the `Configurations` table. This includes:
- IMAP settings (host, port, username, password, connection type)
- SMTP settings (host, port, credentials)
- SFTP settings (host, port, credentials, local/remote paths)

You can update these values directly in the database to change runtime behavior.

## Where to look in code

- `Core/EmailManager.cs` — reads email & downloads attachments.
- `Core/AttachmentManager.cs` — saves attachments, validates them, and triggers notifications/uploads.
- `Infrastructure/SftpFileUploadManager.cs` — uploads valid files to SFTP and updates database status.
- `TickerJobs/Core/EmailProcessorJob.cs` — scheduled job that kicks off the email processing pipeline.
- `Pages/DownloadedFiles.cshtml*` — UI for browsing downloaded attachments.

## Runtime folders

- `attachments/` — downloaded attachments, organized per sender.
- `attachments/Validated/` — attachments that passed validation and are eligible for upload.
- `Downloads/` — sample template file and downloads for the UI.

## Troubleshooting

- Review log files under the app output directory (`<build>/logs` / `<published>/logs`).
- Check PostgreSQL connectivity and migrations.
- Ensure IMAP/SMTP credentials are correct and that the mailbox permits IMAP access.
- Verify SFTP credentials and remote folder permissions.
