# Phase 1: Quickstart Validation

## Prerequisites

- .NET 8 SDK.
- SQL Server LocalDB or a compatible SQL Server instance reachable from `appsettings.Development.json`.
- ContosoDashboard dependencies restored.
- An authenticated training user with seeded role/claims.
- A local document storage directory writable by the application process.

## Start the application

```bash
cd ContosoDashboard
dotnet restore
dotnet run
```

Open the HTTPS URL reported by `dotnet run` and sign in using one of the seeded training accounts.

## Validation scenarios

### 1. Valid upload

1. Navigate to Documents.
2. Select one allowed PDF or image file no larger than 25 MB.
3. Enter a title and category.
4. Optionally associate a project and add tags.
5. Submit.

**Expected**: progress and a success result appear; the document appears in the uploader's list with title, category, upload date, size, and project if selected.

### 2. Invalid upload

1. Submit a file larger than 25 MB.
2. Submit an unsupported file type.
3. Submit a valid file without title or category.

**Expected**: each file has a specific rejection, no incomplete document is listed, and other selected files retain their own outcome.

### 3. Authorized discovery and content

1. Add documents with different titles, categories, tags, uploaders, projects, and dates.
2. Test title/description/tag/uploader/project search.
3. Filter and sort the list.
4. Download an authorized PDF or image and preview PDF/image content.
5. Repeat with an unrelated user.

**Expected**: authorized results and content are returned; inaccessible metadata and bytes are excluded or denied.

### 4. Sharing

1. Share an owned document with a specific user.
2. Share an owned document with an existing project team.
3. Verify recipients receive in-app notifications and find the document under Shared with Me.
4. Attempt sharing or editing as a recipient.

**Expected**: view/download access is granted; recipients cannot edit, replace, share, or delete solely through sharing.

### 5. Team Lead read-only access

1. Use a Team Lead who shares a project team with a document uploader.
2. Open/download the document.
3. Attempt metadata edit, replacement, share, or delete.

**Expected**: view/download succeeds; management actions fail unless the Team Lead has a separate owner/project-manager permission.

### 6. Edit and deletion

1. As owner, edit title, description, category, tags, and replace the file.
2. Confirm deletion.
3. As project manager, delete a document associated with that project.

**Expected**: metadata/file updates are applied, and confirmed deletion removes metadata and local bytes permanently.

### 7. Task and dashboard integration

1. Open an authorized task and add a document.
2. Verify the document inherits the task's project.
3. Verify project members receive an in-app notification.
4. View the dashboard.

**Expected**: task documents are visible to authorized users, project context is inherited, notifications are created, and the dashboard shows document count plus five newest uploads.

### 8. Activity and administrator reports

1. Upload, download, share, and delete documents.
2. As Administrator, open activity/reporting.

**Expected**: actions are represented; report includes uploaded document types, active uploaders, and access patterns.

## Automated validation

Implementation should add focused tests for:

- Upload size/type/metadata failures and interrupted storage/metadata failures.
- Owner, project-member, Team Lead, shared-recipient, project-manager, and administrator authorization matrices.
- Search exclusion and direct download/preview denial.
- Current-permission revocation.
- Replacement and permanent deletion cleanup.
- Dashboard and report aggregation.
