# Implementation Plan: Document Upload and Management

**Branch**: `001-document-upload-management` | **Date**: 2026-12-29 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/001-document-upload-management/spec.md`

## Summary

Add document upload, discovery, preview/download, controlled sharing, task/project association, activity reporting, notifications, and dashboard summaries to the existing ASP.NET Core 8 / Blazor Server application. Use EF Core entities and SQL Server for metadata and permissions, local filesystem storage outside `wwwroot` for file bytes, authenticated server endpoints for content delivery, and a simulated malware check in the offline training runtime.

## Technical Context

- **Language/Version**: C# on ASP.NET Core 8 / .NET 8
- **Primary Dependencies**: Blazor Server, Entity Framework Core 8, SQL Server, Razor Pages, ASP.NET Core authentication and authorization
- **Storage**: SQL Server/LocalDB-compatible EF Core database for metadata; local filesystem outside web-accessible directories for file bytes
- **Testing**: A project-compatible .NET test project to add; no test project currently exists
- **Target Platform**: Local/offline web application, server-side Blazor
- **Project Type**: Existing web application
- **Performance Goals**: Up to 500-document lists and searches within 2 seconds; PDF/image preview within 3 seconds; 25 MB upload within 30 seconds on a typical local network
- **Constraints**: No external cloud identity, malware service, or storage; 25 MB maximum per file; PDF and image preview; no soft deletion or version history
- **Scale/Scope**: Training-scale users and projects; document, access, activity, notification, upload/download/preview flows

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Pre-Design Gate

- **Training-only scope**: PASS — the design is explicitly offline and will document simulated malware and mock authentication limitations.
- **Offline-first/layered design**: PASS — EF Core and local filesystem storage fit the existing layered architecture; storage abstractions are justified by isolated testing and future replacement.
- **Least-privilege security**: PASS — content and all management/search operations require server-side authorization checks on every request.
- **Validated input and consistent data**: PASS — file type, size, required metadata, and final database/file state require validation and transactional or compensating cleanup.
- **Tested/maintainable**: PASS — focused service, authorization, storage-failure, and endpoint tests are required.

No unresolved constitution gate is currently present.

### Post-Design Re-check

- **Training-only scope**: PASS — all design choices remain local/offline and the malware check is explicitly simulated.
- **Offline-first/layered design**: PASS — the design keeps UI, domain/services, EF Core, and filesystem storage separated without introducing external runtime dependencies.
- **Least-privilege security**: PASS — the data model distinguishes ownership, project access, Team Lead read access, explicit grants, and Administrator audit access; every content contract rechecks authorization.
- **Validated input and consistent data**: PASS — file validation, required metadata, inherited task/project context, explicit grants, activity, and compensating cleanup are documented.
- **Tested/maintainable**: PASS — the quickstart defines runnable scenarios and focused authorization/storage/service tests are included in the planned structure.

## Project Structure

### Documentation (this feature)

```text
specs/001-document-upload-management/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── documents.md
└── tasks.md              # Not created by /speckit.plan
```

### Source Code (repository root)

```text
ContosoDashboard/
├── Data/
│   └── ApplicationDbContext.cs
├── Models/
│   ├── Document.cs
│   ├── DocumentAccessGrant.cs
│   ├── DocumentTag.cs
│   └── DocumentActivity.cs
├── Services/
│   ├── DocumentService.cs
│   ├── DocumentAuthorizationService.cs
│   └── DocumentStorageService.cs
├── Pages/
│   ├── Documents.razor
│   └── DocumentContent.cshtml

ContosoDashboard.Tests/
├── DocumentAuthorizationTests.cs
├── DocumentServiceTests.cs
└── DocumentStorageTests.cs
```

**Structure Decision**: Extend the existing single-project ASP.NET Core/Blazor Server application. Keep UI pages in `Pages`, persistence entities in `Models` and `Data`, authorization and storage behind services, and use authenticated Razor Page or controller endpoints for byte delivery. Do not add a separate API deployment or frontend project.

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None | Not applicable | Not applicable |
