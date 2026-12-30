# Phase 1: Document Contracts

The Blazor UI uses application services for document operations. Byte delivery and upload transfer use authenticated HTTP endpoints because browsers need direct request/response semantics.

Document HTTP endpoints use the `/api` prefix so they do not conflict with the Blazor `/documents` page.

## Authentication

Every endpoint requires the existing cookie-authenticated user. Authorization failures return `404` for hidden resources where possible, or `403` for explicitly known but forbidden management operations.

## Upload

`POST /api/documents/upload`

Multipart form fields:

- `Files`: one or more files.
- `Title`: required for single-file upload; for multi-file upload, UI supplies per-file metadata.
- `Category`: required allowed category value (persisted as text).
- `Description`: optional.
- `ProjectId`: optional.
- `TaskId`: optional.
- `Tags`: optional repeated values.

Result:

- HTTP `200` with one result per file.
- Each result includes `fileName`, `success`, `documentId`, and `errorCode/message`.
- HTTP `400` for a malformed overall request.
- HTTP `403` if the requester cannot upload to the selected project/task.

## Search/List

`GET /api/documents/list`

Query parameters:

- `search`
- `category`
- `projectId`
- `fromUtc`
- `toUtc`
- `sort`: `title`, `uploaded`, `category`, `size`
- `direction`: `asc`, `desc`
- `sharedOnly`
- `taskId`

The response contains only metadata the requester is authorized to see.

## Metadata

`PUT /api/documents/update?documentId={documentId}`

Body: title, description, category, tags.

Authorization: owner only.

`POST /api/documents/replace?documentId={documentId}`

Multipart: `File`, maximum 25 MB.

Authorization: owner only.

## Download

`GET /api/documents/download?documentId={documentId}`

Checks current authorization immediately before delivery. Success uses the server-confirmed content type and `Content-Disposition: attachment`.

## Preview

`GET /api/documents/preview?documentId={documentId}`

Only PDF and supported image content types are served inline. Success uses `Content-Disposition: inline`; unauthorized or unsupported requests are denied.

## Delete

`DELETE /api/documents/delete?documentId={documentId}`

Authorization: owner or Project Manager for a document associated with that manager's project.

Success permanently removes local bytes and database metadata. A storage failure must not present deletion as complete unless cleanup is successfully verified.

## Sharing

`POST /api/documents/share?documentId={documentId}`

Body:

```json
{
  "userIds": [4],
  "projectIds": [1]
}
```

Authorization: owner only.

On success, create access grants and in-app notifications for the recipients represented by user IDs and project-team members.

`DELETE /api/documents/revoke-share?documentId={documentId}&grantId={grantId}`

Authorization: owner only. Revocation is effective immediately for subsequent access checks.

## Dashboard and Reports

Dashboard metadata is exposed through `DocumentService`/`DashboardService` rather than a public API:

- current user's owned document count
- five newest owned documents
- recent document activity for authorized UI contexts

`GET /api/administration/document-reports`

Administrator-only report request. The response includes:

- most uploaded document types
- most active uploaders
- document access/download patterns
