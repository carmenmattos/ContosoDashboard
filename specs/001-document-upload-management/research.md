# Phase 0: Research

## Decision: Persist document metadata in EF Core; store bytes in local filesystem

- **Decision**: Store title, category, description, tags, uploader, project/task links, grants, and activity in EF Core/SQL Server. Store file bytes outside `wwwroot` in a configurable application-data directory, with a random opaque storage identifier and server-controlled path.
- **Rationale**: This matches the existing EF Core architecture and SQL Server constraint while keeping file bytes outside static web access. It also keeps metadata queries and authorization decisions in one database transaction.
- **Alternatives considered**:
  - Store files as database blobs: rejected because file replacement and large-file handling would add database load and do not fit the local-file requirement.
  - Store files under `wwwroot`: rejected because static exposure could bypass authorization.
  - External/object storage: rejected by the offline-first constitution and FR-021.

## Decision: Enforce support and size at both UI and server boundaries

- **Decision**: Accept PDF, Microsoft Word, Excel, PowerPoint, text, JPEG, and PNG using a server-maintained extension/MIME allowlist plus file signature checks where practical. Reject `>25 MB` before persistence and stream creation.
- **Rationale**: Client validation improves feedback, but only server validation can enforce FR-002 and FR-003. Allowlisting content signatures reduces but does not eliminate disguised-file risk in this training implementation.
- **Alternatives considered**:
  - Extension-only validation: rejected because metadata can be misleading.
  - Real malware scanner: deferred as external and out of scope; the offline design uses a simulated check.

## Decision: Use a service-level authorization policy with one content endpoint

- **Decision**: Implement a central `DocumentAuthorizationService` that resolves owner, project membership/manager, Team Lead shared-team access, explicit grants, and Administrator access. Search and management calls use the same decisions; authenticated download and preview endpoints perform authorization immediately before delivery.
- **Rationale**: Centralizing authorization prevents metadata/content divergence and makes the Team Lead exception explicit.
- **Alternatives considered**:
  - UI-only authorization: rejected by FR-022 and the constitution.
  - Separate ad hoc checks in every Razor component: rejected because it increases inconsistent and deny-by-error risk.

## Decision: Model explicit user and project-team access grants

- **Decision**: Add `DocumentAccessGrant` rows with a document ID and either a recipient user ID or project team/project ID. Sharing with a project team uses the existing `ProjectMember` membership, not a new team identity.
- **Rationale**: It represents revocable explicit sharing and distinguishes read access from owner/manager management rights.
- **Alternatives considered**:
  - Single document-user table only: rejected because it would duplicate project membership and not support team sharing.
  - Infer all access from project membership: rejected because explicit cross-project sharing must remain possible.

## Decision: Transactional upload and compensating deletion

- **Decision**: Validate metadata and file, simulate malware check, write the file to local storage, add metadata and audit/activity state, then commit. If metadata persistence fails, delete the orphaned file. Upload replacement similarly validates and writes a new opaque file before updating metadata; on failure leave the old file and record intact.
- **Rationale**: This prevents incomplete documents and partial replace operations while remaining compatible with SQL Server and local filesystem.
- **Alternatives considered**:
  - Save metadata first: rejected because storage failure could present unavailable documents.
  - Database transaction spanning filesystem: rejected because EF transactions cannot make filesystem writes atomic.

## Decision: Add focused notification types and document activity records

- **Decision**: Extend existing notification data through a document-related notification type and optional document reference fields, or a clearly separate link field. Activity records capture action, actor, document snapshot identifiers, timestamp, and optional user/project context.
- **Rationale**: The existing notification service already supports in-app notices; document activity needs an immutable administrative audit trail.
- **Alternatives considered**:
  - Reuse generic system notifications only: rejected because linking and reporting would be brittle.
  - Log to a text file: rejected because administrators need queryable reports.

## Resolved Clarifications

All feature unknowns are resolved by the approved specification, existing project architecture, and constitution:

- File storage location: configurable local application-data directory outside `wwwroot`.
- Malware check: explicit training-only simulation, fail closed.
- Team sharing: existing project team/project membership.
- API/UI boundary: Razor/Blazor UI with authenticated HTTP endpoints for file upload/content delivery.
- Test framework: no existing test project; implement a focused test project during implementation planning/implementation.
