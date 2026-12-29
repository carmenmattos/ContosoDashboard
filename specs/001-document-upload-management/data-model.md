# Phase 1: Data Model

## Document

| Field | Type | Rules |
|---|---|---|
| DocumentId | int, key | Generated |
| Title | string | Required, 1–255 characters |
| Description | string? | Optional, maximum 2000 characters |
| Category | string (stored as text; enum in C# via EF Core string conversion) | Required; allowed values: "Project Documents", "Team Resources", "Personal Files", "Reports", "Presentations", "Other" |
| Tags | collection | Optional user-defined tags, trimmed and deduplicated |
| UploaderId | int, required | Existing `User` relationship |
| UploadDateUtc | DateTime | Set on creation |
| SizeBytes | long | 1–26,214,400 bytes; exactly the stored file size |
| OriginalFileName | string | Required, metadata only; never used as a storage path |
| ContentType | string | Server-confirmed allowlisted MIME type |
| StorageKey | string | Random opaque key; no user-controlled path |
| ProjectId | int? | Optional existing project |
| TaskId | int? | Optional existing task; must inherit its project |
| MalwareStatus | enum | Pending, PassedSimulation, Rejected |
| IsAvailable | bool | True only after validation and metadata commit |

Relationships:

- One uploader (`User`) to many documents.
- Optional project and task associations.
- One document to many tags, grants, and activity records.
- Deletion removes storage bytes and metadata permanently; no soft deletion.

## DocumentTag

| Field | Rules |
|---|---|
| DocumentTagId | Key |
| DocumentId | Required FK |
| Name | Required, trimmed, 1–50 characters; unique per document |

## DocumentAccessGrant

| Field | Rules |
|---|---|
| DocumentAccessGrantId | Key |
| DocumentId | Required FK |
| UserId | Optional FK; mutually exclusive with ProjectId |
| ProjectId | Optional FK representing existing project-team sharing; mutually exclusive with UserId |
| GrantedByUserId | Required existing uploader/authorized owner |
| GrantedAtUtc | Creation timestamp |

Access grant creation is an explicit sharing action. Revocation removes subsequent access unless another access source (ownership, project membership/management, Team Lead relationship, or administrator role) still applies.

## DocumentActivity

| Field | Rules |
|---|---|
| DocumentActivityId | Key |
| DocumentId | Nullable only for a failed/deleted record context if audit requirements need an identifier |
| Action | Upload, Download, Preview, UpdateMetadata, ReplaceFile, Delete, Share, RevokeShare |
| ActorUserId | Required existing user |
| OccurredAtUtc | Required |
| ProjectId | Optional snapshot/context |
| TaskId | Optional snapshot/context |
| Outcome | Success or Denied |

Only successful uploads/downloads/deletes/shares are documented by FR-020, but denied attempts may be recorded for security review.

## Notification

Use existing `Notification` entity and add document context fields if needed:

| Field | Rules |
|---|---|
| DocumentId | Optional FK for document sharing/project updates |
| UserId | Existing recipient |
| Type | Add `DocumentShared` and `ProjectDocumentAdded` |
| Title/Message | Server-generated with document title |

## Validation and State Rules

- Required title/category; category must match one of the allowed values and be persisted as text.
- Project association requires requester access to the selected project.
- Task association must be an existing accessible task and `ProjectId` must be inherited from that task.
- Personal/no-project documents remain owner-visible plus explicit shares and administrators.
- Before file availability: size/type/signature, malware simulation, local write, and metadata commit must all succeed.
- Owner may edit metadata/replace file.
- Project manager may delete project-associated documents.
- Team Lead read access is granted only through at least one shared project-team membership and never management rights.
- Administrator has audit/download access; role does not alter owner-only edit/share behavior unless separately permitted.
- Every download/preview checks current permissions and existence.
