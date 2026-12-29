# Phase 1: Document Contracts

The Blazor UI uses application services for document operations. Byte delivery and upload transfer use authenticated HTTP endpoints because browsers need direct request/response semantics.

## Authentication

Every endpoint requires the existing cookie-authenticated user. Authorization failures return `404` for hidden resources where possible, or `403` for explicitly known but forbidden management operations.

## Upload

`POST /documents/upload`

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

`GET /documents`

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

`PUT /documents/{documentId}`

Body: title, description, category, tags.

Authorization: owner only.

`POST /documents/{documentId}/replace`

Multipart: `File`, maximum 25 MB.

Authorization: owner only.

## Download

`GET /documents/{documentId}/download`

Checks current authorization immediately before delivery. Success uses the server-confirmed content type and `Content-Disposition: attachment`.

## Preview

`GET /documents/{documentId}/preview`

Only PDF and supported image content types are served inline. Success uses `Content-Disposition: inline`; unauthorized or unsupported requests are denied.

## Delete

`DELETE /documents/{documentId}`

Authorization: owner or Project Manager for a document associated with that manager's project.

Success permanently removes local bytes and database metadata. A storage failure must not present deletion as complete unless cleanup is successfully verified.

## Sharing

`POST /documents/{documentId}/share`

Body:

```json
{
  "userIds": [4],
  "projectIds": [1]
}
```

Authorization: owner only.

On success, create access grants and in-app notifications for the recipients represented by user IDs and project-team members.

`DELETE /documents/{documentId}/share/{grantId}`

Authorization: owner only. Revocation is effective immediately for subsequent access checks.

## Dashboard and Reports

Dashboard metadata is exposed through `DocumentService`/`DashboardService` rather than a public API:

- current user's owned document count
- five newest owned documents
- recent document activity for authorized UI contexts

`GET /administration/document-reports`

Administrator-only report request. The response includes:

- most uploaded document types
- most active uploaders
- document access/download patterns
