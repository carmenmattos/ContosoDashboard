<!--
Sync Impact Report
Version change: Unratified scaffold → 1.0.0
Modified principles: None; this establishes the initial five principles.
Added sections: Core Principles (five principles), Project Constraints, Development Workflow.
Removed sections: None.
-->

# ContosoDashboard Constitution

## Core Principles

### I. Training-Only Scope

Every change MUST support ContosoDashboard's educational purpose. The application MUST be
described as training-only and not production-ready. Mock authentication, simplified controls, and
known limitations MUST remain clearly documented; training behavior MUST NOT be presented as a
production security pattern.

### II. Offline-First, Layered Design

Features MUST work locally without cloud services or external runtime dependencies unless an
approved specification explicitly changes that constraint. UI, business logic, and infrastructure
responsibilities MUST remain separated. Infrastructure abstractions MUST be used when they enable
local operation, isolated testing, or a credible implementation swap; abstractions and rewrites
without a demonstrated need MUST be avoided.

### III. Least-Privilege Security

Authentication and authorization MUST be enforced on the server and at service boundaries, not
solely in the UI. Resource access MUST be scoped to the authenticated user's permissions, including
ownership or membership checks where applicable. User-controlled input MUST NOT be trusted for
resource paths or access decisions. Security limitations and any exceptions MUST be documented;
security-sensitive behavior MUST have tests for allowed and denied access.

### IV. Validated Input and Consistent Data

Inputs MUST be validated at system boundaries, and business rules MUST be enforced before data is
persisted. Changes MUST preserve entity relationships and prevent partial or orphaned state when
operations span storage and the database. Persistence or contract changes MUST include appropriate
validation and compatibility checks.

### V. Tested, Maintainable Changes

New behavior and bug fixes MUST include focused automated tests for their expected behavior and
important failure cases. Changes MUST be validated with the applicable test suite and build; any
validation that cannot be run or any remaining failure MUST be reported. Code and documentation
MUST keep the training implementation understandable and its operational limitations explicit.

## Project Constraints

ContosoDashboard uses ASP.NET Core 8, Blazor Server, Entity Framework Core, and SQL Server (LocalDB or compatible local container/instance). Local development and training MUST remain usable offline. File handling MUST use local
storage outside web-accessible directories and authorization-controlled access paths. Storage
abstractions MAY support a future migration, but cloud services and production identity providers
are not part of the current training runtime. Project documentation and specifications MUST
distinguish current behavior from proposed or future capabilities.
Database queries and page loads SHOULD avoid unnecessary overhead to keep local training performance responsive.

## Development Workflow

Feature specifications MUST identify user-visible behavior, authorization boundaries, data
validation, offline/local requirements, and testable acceptance criteria. Plans MUST account for
the existing layered architecture and keep scope proportionate to the training purpose.
Implementation MUST follow the approved specification, add or update automated tests, and update
documentation when behavior, setup, or known limitations change. Before review, run the relevant
tests and build; reviewers MUST verify security boundaries, data consistency, offline operation,
and consistency with this constitution. Deviations MUST be explained and approved through the
governance process.

## Governance

This constitution governs project specifications, plans, implementation, and review. Amendments
MUST include a written rationale and an assessment of impacts on existing behavior and project
constraints. A project maintainer MUST review and approve the amendment before it is treated as
authoritative. Related specifications and plans MUST be reconciled when an amendment changes their
requirements.

Versioning follows Semantic Versioning: MAJOR for incompatible principle or governance changes,
MINOR for new principles or materially expanded requirements, and PATCH for clarifications or
non-semantic refinements. Every amendment MUST update the version and last-amended date.

Implementation and review MUST check compliance with this constitution. Non-compliance MUST be
corrected or documented with its rationale and maintainer approval before merge. Reviewers MUST
not treat this training project's mock controls or documented examples as production approval.

**Version**: 1.0.0 | **Ratified**: 2026-12-28 | **Last Amended**: 2026-12-28
