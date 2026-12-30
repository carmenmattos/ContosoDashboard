# Tasks: Document Upload and Management

**Input**: Design documents from `/specs/001-document-upload-management/`
**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Focused automated tests are required by the constitution and quickstart; these tasks cover authorization, storage, upload, search, and reporting behavior.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and shared feature structure

- [X] T001 [P] Update the document storage configuration section and default local application-data directory setting in `ContosoDashboard/appsettings.json` and `ContosoDashboard/appsettings.Development.json`
- [X] T002 [P] Add the document test project `ContosoDashboard.Tests/ContosoDashboard.Tests.csproj` with Microsoft.NET.Test.Sdk, xUnit, EF Core in-memory support, and references to `ContosoDashboard/ContosoDashboard.csproj`
- [X] T003 [P] Create the document feature folders `ContosoDashboard/Models/`, `ContosoDashboard/Services/`, `ContosoDashboard/Pages/`, and `ContosoDashboard/Data/Migrations/` if missing
- [X] T004 Add reusable upload and document DTO request/response types in `ContosoDashboard/Models/DocumentContracts.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core persistence, authorization, and storage infrastructure required by every user story

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [X] T005 [P] Implement Document in `ContosoDashboard/Models/Document.cs` with DocumentId "Generated"; Title "Required, 1–255 characters"; Description "Optional, maximum 2000 characters"; Category "Required, stored as text via EF Core conversion; allowed values: Project Documents, Team Resources, Personal Files, Reports, Presentations, Other"; Tags "Optional user-defined tags, trimmed and deduplicated"; UploaderId "Required"; UploadDateUtc "Set on creation"; SizeBytes "1–26,214,400 bytes; exactly the stored file size"; OriginalFileName "Required, metadata only; never used as a storage path"; ContentType "Server-confirmed allowlisted MIME type"; StorageKey "Random opaque key; no user-controlled path"; ProjectId "Optional"; TaskId "Optional; must inherit its project"; MalwareStatus "Pending, PassedSimulation, Rejected"; IsAvailable "True only after validation and metadata commit" in `ContosoDashboard/Models/Document.cs`
- [X] T006 [P] Implement DocumentTag in `ContosoDashboard/Models/DocumentTag.cs` with DocumentTagId "Key", DocumentId "Required FK", and Name "Required, trimmed, 1–50 characters; unique per document"
- [X] T007 [P] Implement DocumentAccessGrant in `ContosoDashboard/Models/DocumentAccessGrant.cs` with DocumentAccessGrantId "Key", DocumentId "Required FK", UserId "Optional FK; mutually exclusive with ProjectId", ProjectId "Optional FK representing existing project-team sharing; mutually exclusive with UserId", GrantedByUserId "Required existing uploader/authorized owner", and GrantedAtUtc "Creation timestamp"
- [X] T008 [P] Implement DocumentActivity in `ContosoDashboard/Models/DocumentActivity.cs` with DocumentActivityId "Key", DocumentId "Nullable only for a failed/deleted record context if audit requirements need an identifier", Action "Upload, Download, Preview, UpdateMetadata, ReplaceFile, Delete, Share, RevokeShare", ActorUserId "Required existing user", OccurredAtUtc "Required", ProjectId "Optional snapshot/context", TaskId "Optional snapshot/context", and Outcome "Success or Denied"
- [X] T009 Add EF Core entity sets and required relationships for Document, DocumentTag, DocumentAccessGrant, and DocumentActivity in `ContosoDashboard/Data/ApplicationDbContext.cs`
- [X] T010 Extend the existing Notification entity in `ContosoDashboard/Models/Notification.cs` with DocumentId "Optional FK for document sharing/project updates", UserId "Existing recipient", Type "Add DocumentShared and ProjectDocumentAdded", and Title/Message "Server-generated with document title"
- [X] T011 Create an EF Core migration for document entities, grants, tags, activity, indexes, and notification document context in `ContosoDashboard/Data/Migrations/`
- [X] T012 Implement local filesystem storage with server-controlled random opaque paths outside `wwwroot` in `ContosoDashboard/Services/DocumentStorageService.cs`
- [X] T013 Implement centralized owner, project membership/manager, Team Lead shared-team, explicit grant, and Administrator authorization decisions in `ContosoDashboard/Services/DocumentAuthorizationService.cs`
- [X] T014 Implement server-side upload allowlists, signature checks where practical, maximum size, required metadata, and malware simulation in `ContosoDashboard/Services/DocumentService.cs`
- [X] T015 Register `DocumentStorageService`, `DocumentAuthorizationService`, `DocumentService`, and dashboard/report services and document storage options in `ContosoDashboard/Program.cs`
- [X] T016 Add authenticated document upload, download, preview, delete, and share endpoint routing in `ContosoDashboard/Pages/DocumentContent.cshtml.cs` and `ContosoDashboard/Pages/DocumentContent.cshtml`
- [X] T017 [P] Add authorization matrix tests for owner, project member, Team Lead, explicit recipient, project manager, administrator, and denied users in `ContosoDashboard.Tests/DocumentAuthorizationTests.cs`
- [X] T018 [P] Add storage tests for write, replace, orphan cleanup, delete, and failure behavior in `ContosoDashboard.Tests/DocumentStorageTests.cs`

**Checkpoint**: Foundation ready; all user stories can now begin

---

## Phase 3: User Story 1 - Upload and organize documents (Priority: P1) 🎯 MVP

**Goal**: Allow authorized employees to upload valid work documents with required metadata and see per-file outcomes and personal document results.

**Independent Test**: Upload a valid supported file no larger than 25 MB with title and category, verify progress and success plus appearance in the owner's list, then reject oversized, unsupported, missing-metadata, malware-failed, and unauthorized-project files.

### Tests for User Story 1

- [X] T019 [P] [US1] Add upload validation tests for title/category, category allowlist, 25 MB limit, and supported MIME/extension/signature checks in `ContosoDashboard.Tests/DocumentServiceTests.cs`
- [X] T020 [US1] Add interrupted upload and compensating cleanup tests for storage and metadata failures in `ContosoDashboard.Tests/DocumentServiceTests.cs`
- [X] T021 [P] [US1] Add project/task authorization and inheritance tests for uploads in `ContosoDashboard.Tests/DocumentAuthorizationTests.cs`

### Implementation for User Story 1

- [X] T022 [P] [US1] Implement `POST /api/documents/upload` multipart handling and one success/failure result per file in `ContosoDashboard/Pages/DocumentContent.cshtml.cs`
- [X] T023 [P] [US1] Implement per-file metadata validation and category allowlist in `ContosoDashboard/Services/DocumentService.cs`
- [X] T024 [P] [US1] Implement random StorageKey generation and transactional-or-compensating local byte write in `ContosoDashboard/Services/DocumentStorageService.cs`
- [X] T025 [US1] Implement malware simulation, metadata commit, IsAvailable assignment, and upload activity recording in `ContosoDashboard/Services/DocumentService.cs`
- [X] T026 [US1] Implement project and task association validation so TaskId "must inherit its project" and the selected project requires requester access in `ContosoDashboard/Services/DocumentService.cs`
- [X] T027 [US1] Create the Documents page upload UI with no more than three clicks, progress, and per-file results in `ContosoDashboard/Pages/Documents.razor`
- [X] T028 [US1] Display Personal Uploaded Documents with title, category, upload date, file size, and optional project in `ContosoDashboard/Pages/Documents.razor`
- [X] T029 [US1] Record successful uploads and denied/failed upload attempts as DocumentActivity outcomes in `ContosoDashboard/Services/DocumentService.cs`

**Checkpoint**: User Story 1 should upload, validate, organize, and independently test document intake

---

## Phase 4: User Story 2 - Find and access documents (Priority: P1)

**Goal**: Provide permission-aware discovery, sorting, filtering, search, download, preview, metadata update, replacement, and deletion.

**Independent Test**: Seed documents with distinct metadata and associations, verify authorized search/filter/sort/download/preview and metadata actions, deny direct and search access for unauthorized users, and verify permanent deletion.

### Tests for User Story 2

- [ ] T030 [P] [US2] Add search exclusion and filter/sort tests for title, description, tags, uploader, project, category, date, and size in `ContosoDashboard.Tests/DocumentServiceTests.cs`
- [ ] T031 [P] [US2] Add direct download/preview, Team Lead read-only, current-permission revocation, and unsupported-preview tests in `ContosoDashboard.Tests/DocumentAuthorizationTests.cs`
- [ ] T032 [US2] Add metadata replacement and permanent deletion cleanup tests in `ContosoDashboard.Tests/DocumentServiceTests.cs`

### Implementation for User Story 2

- [ ] T033 [P] [US2] Implement authorized document list/search/sort/filter queries in `ContosoDashboard/Services/DocumentService.cs`
- [ ] T034 [P] [US2] Implement GET /api/documents/list` query parameter handling and authorization-filtered metadata responses in `ContosoDashboard/Pages/DocumentContent.cshtml.cs`
- [ ] T035 [P] [US2] Implement the searchable/filterable/sortable document list UI in `ContosoDashboard/Pages/Documents.razor`
- [ ] T036 [US2] Implement owner-only `PUT /api/documents/update` metadata updates and DocumentTag "trimmed, 1–50 characters; unique per document" handling in `ContosoDashboard/Services/DocumentService.cs`
- [ ] T037 [US2] Implement owner-only file replacement in `ContosoDashboard/Services/DocumentService.cs` so replacement remains intact on failure and uses SizeBytes "1–26,214,400 bytes; exactly the stored file size"
- [ ] T038 [US2] Implement `GET /api/documents/download` and `GET /api/documents/preview` with current authorization and server-confirmed content type in `ContosoDashboard/Pages/DocumentContent.cshtml.cs`
- [ ] T039 [US2] Implement PDF/image preview links and download controls in `ContosoDashboard/Pages/Documents.razor`
- [ ] T040 [US2] Implement owner or Project Manager deletion, user confirmation, permanent metadata/byte removal, and failure-safe response in `ContosoDashboard/Services/DocumentService.cs`
- [ ] T041 [US2] Record download, preview, update, replacement, and deletion activity in `ContosoDashboard/Services/DocumentService.cs`

**Checkpoint**: User Stories 1 and 2 should each work independently with permission-filtered discovery and content access

---

## Phase 5: User Story 3 - Share documents and collaborate (Priority: P2)

**Goal**: Let owners share documents with users or project teams, notify recipients, expose Shared with Me, and associate task documents with projects.

**Independent Test**: Share to a user and project team, verify notifications and recipient discovery, deny non-recipients, and verify task upload inheritance and project-member notification.

### Tests for User Story 3

- [ ] T042 [P] [US3] Add explicit user/project sharing, revocation, recipient-view-only, and non-recipient-denial tests in `ContosoDashboard.Tests/DocumentAuthorizationTests.cs`
- [ ] T043 [P] [US3] Add task document inheritance and project-member notification tests in `ContosoDashboard.Tests/DocumentServiceTests.cs`

### Implementation for User Story 3

- [ ] T044 [P] [US3] Implement DocumentAccessGrant creation and revocation with mutually exclusive user/project targets in `ContosoDashboard/Services/DocumentService.cs`
- [ ] T045 [P] [US3] Implement owner-only `POST /api/documents/share` and `DELETE /api/documents/revoke-share` in `ContosoDashboard/Pages/DocumentContent.cshtml.cs`
- [ ] T046 [US3] Create in-app `DocumentShared` notifications for explicit recipient users and project-team recipients in `ContosoDashboard/Services/NotificationService.cs`
- [ ] T047 [US3] Add the Shared with Me document view and recipient-only access controls in `ContosoDashboard/Pages/Documents.razor`
- [ ] T048 [US3] Add task document upload and inherited project association to `ContosoDashboard/Pages/Tasks.razor` and `ContosoDashboard/Services/DocumentService.cs`
- [ ] T049 [US3] Create `ProjectDocumentAdded` notifications for project members while excluding the owner if policy requires no self-notice in `ContosoDashboard/Services/NotificationService.cs`
- [ ] T050 [US3] Record Share and RevokeShare actions with success or denied outcome in `ContosoDashboard/Services/DocumentService.cs`

**Checkpoint**: User Stories 1, 2, and 3 should operate independently and collaboration sharing should not grant management rights

---

## Phase 6: User Story 4 - See document activity and reporting (Priority: P2)

**Goal**: Show recent owned documents and document count on the dashboard and provide Administrator-only document activity reports.

**Independent Test**: Perform upload/download/delete/share operations and verify five newest owned documents, owned count, activity records, and Administrator report aggregates.

### Tests for User Story 4

- [ ] T051 [P] [US4] Add dashboard count and five-newest-owned-document tests in `ContosoDashboard.Tests/DocumentServiceTests.cs`
- [ ] T052 [P] [US4] Add Administrator-only activity and report aggregation tests in `ContosoDashboard.Tests/DocumentAuthorizationTests.cs`

### Implementation for User Story 4

- [ ] T053 [P] [US4] Implement owned document count and five newest upload queries in `ContosoDashboard/Services/DashboardService.cs`
- [ ] T054 [P] [US4] Add recent-document and document-count dashboard UI in `ContosoDashboard/Pages/Index.razor`
- [ ] T055 [US4] Implement Administrator-only document report queries for uploaded types, active uploaders, and access patterns in `ContosoDashboard/Services/DocumentActivityReportService.cs`
- [ ] T056 [US4] Implement `GET /api/administration/document-reports` with Administrator authorization in `ContosoDashboard/Pages/DocumentContent.cshtml.cs`
- [ ] T057 [US4] Add the Administrator document report UI in `ContosoDashboard/Pages/DocumentReports.razor`
- [ ] T058 [US4] Ensure every upload, download, preview, delete, share, and revoke action writes queryable DocumentActivity context in `ContosoDashboard/Services/DocumentService.cs`

**Checkpoint**: All user stories should be independently functional and the dashboard/report layer should reflect authorized activity

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Improvements that affect multiple user stories and final validation

- [ ] T059 [P] Add end-to-end quickstart validation coverage for valid/invalid upload, discovery, sharing, Team Lead access, task integration, dashboard, and reports in `ContosoDashboard.Tests/`
- [ ] T060 [P] Review and tighten UI and endpoint authorization checks so all metadata and content requests use `DocumentAuthorizationService` in `ContosoDashboard/Pages/` and `ContosoDashboard/Services/`
- [ ] T061 Add pagination/index tuning and efficient joins for up to 500-document lists and two-second searches in `ContosoDashboard/Data/ApplicationDbContext.cs` and `ContosoDashboard/Services/DocumentService.cs`
- [ ] T062 [P] Update training-only setup documentation for local storage, simulated malware, and mock authentication in `README.md` and `specs/001-document-upload-management/quickstart.md`
- [ ] T063 Add storage path and user-controlled input safety review in `ContosoDashboard/Services/DocumentStorageService.cs`
- [ ] T064 Run the focused test project, the existing application build, and quickstart validation, reporting any remaining failures in `ContosoDashboard.Tests/` and `specs/001-document-upload-management/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion; BLOCKS every user story
- **User Stories (Phases 3–6)**: All depend on Foundational completion
  - Start in priority order P1 US1, P1 US2, P2 US3, P2 US4
  - US1, US2, US3, and US4 may proceed in parallel after the foundation is complete if staffed
- **Polish (Phase 7)**: Depends on all selected user-story phases being complete

### User Story Dependencies

- **User Story 1 (P1)**: Independent; depends only on Foundational
- **User Story 2 (P1)**: Independent; depends on Foundational and reuses US1 document entities/content operations
- **User Story 3 (P2)**: Independent; depends on Foundational and reuses US1 document and US2 access operations
- **User Story 4 (P2)**: Independent; depends on Foundational and consumes DocumentActivity from US1–US3

### Within Each User Story

- Tests are written before implementation and must fail before implementation
- Entities and validation before services
- Services before endpoints and UI
- Core implementation before integration
- Story implementation completes before its checkpoint is accepted

## Parallel Opportunities

- Setup tasks T001–T003 can run in parallel; T004 follows the folder check in T003
- Foundational model tasks T005–T008 can run in parallel; T017 and T018 tests can run in parallel after their service foundations
- US1 tests T019 and T021 can run in parallel; T020 shares the DocumentServiceTests file with T019
- US1 implementation tasks T022–T024 can run in parallel
- US2 query/UI tasks T033–T035 can run in parallel after entity foundations exist
- US3 grant/tasks and notification work T044, T046, T047 can run in parallel once the service contract exists
- US4 dashboard UI and report service tasks T053–T057 can run in parallel once activity data is available
- Different user stories can be staffed independently after Phase 2

## Parallel Example: User Story 1

```bash
Task: "T019 [P] [US1] Add upload validation tests"
Task: "T020 [US1] Add interrupted upload cleanup tests"
Task: "T021 [P] [US1] Add project/task authorization tests"
Task: "T022 [P] [US1] Implement POST /documents/upload"
Task: "T023 [P] [US1] Implement metadata validation"
Task: "T024 [P] [US1] Implement local byte storage"
```

## Parallel Example: User Story 2

```bash
Task: "T030 [P] [US2] Add search/filter/sort tests"
Task: "T031 [P] [US2] Add direct-access and revocation tests"
Task: "T033 [P] [US2] Implement authorized document queries"
Task: "T034 [P] [US2] Implement GET /documents"
Task: "T035 [P] [US2] Implement document list UI"
```

## Parallel Example: User Story 3

```bash
Task: "T042 [P] [US3] Add sharing and revocation tests"
Task: "T043 [P] [US3] Add task inheritance tests"
Task: "T044 [P] [US3] Implement access grants"
Task: "T046 [US3] Implement document notifications"
Task: "T047 [US3] Implement Shared with Me UI"
```

## Parallel Example: User Story 4

```bash
Task: "T051 [P] [US4] Add dashboard aggregation tests"
Task: "T052 [P] [US4] Add report authorization tests"
Task: "T053 [P] [US4] Implement dashboard queries"
Task: "T054 [P] [US4] Implement dashboard UI"
Task: "T055 [US4] Implement Administrator report queries"
```

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational
3. Complete Phase 3: User Story 1
4. **STOP and VALIDATE**: Test valid and invalid uploads independently
5. Deploy/demo the document intake increment if ready

### Incremental Delivery

1. Complete Setup + Foundational → foundation ready
2. Add User Story 1 → validate upload independently → deploy/demo MVP
3. Add User Story 2 → validate discovery/access independently → deploy/demo
4. Add User Story 3 → validate sharing/task collaboration → deploy/demo
5. Add User Story 4 → validate dashboard/reporting → deploy/demo

### Parallel Team Strategy

With multiple developers:

1. Team completes Setup + Foundational together
2. Once Foundational is complete:
   - Developer A: User Story 1
   - Developer B: User Story 2
   - Developer C: User Story 3
   - Developer D: User Story 4
3. Each story completes and validates independently

## Notes

- [P] tasks use different files and have no dependency on an incomplete task
- [US1]–[US4] labels map tasks to their independent user-story phases
- Every task includes an exact file path
- Data-model constraints are quoted verbatim where relevant
- Stop at each checkpoint to validate the story independently
- Commit after each task or logical task group
