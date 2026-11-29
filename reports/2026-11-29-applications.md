# Applications P1 Report — 2026-11-29

## 1. What I did
Added unified application tracking with linked-opportunity and manual-entry creation, user-owned paginated listing, details, status and notes updates, deletion, and per-user statistics. Application records retain project title, description, URL, budget, currency, budget type, and submitted proposal snapshots. Creating an application records the user's application; no external platform submission is performed.

## 2. Files changed and commits
- Added `Models/Application.cs`, application status/source enums, EF configuration, `AppDbContext` set, and `User` navigation.
- Generated `Migrations/20261129104540_AddApplications.cs` and updated the model snapshot. Migration is not applied.
- Added `Dtos/ApplicationDtos.cs`, `Endpoints/ApplicationEndpoints.cs`, and endpoint registration in `Program.cs`.

Commits:
- `30f4e12 feat(applications): add application entity and migration`
- `44e167e feat(applications): add application entity and migration` (regenerated migration and added project description snapshot)
- `d588b10 feat(applications): add tracking endpoints`

## 3. Endpoints added
All routes require authentication. `UserId` is obtained from the JWT claim.

- `POST /api/applications` — record an application for an active opportunity.
- `POST /api/applications/manual` — record an external application; accepts an optional matching `opportunityId`.
- `GET /api/applications?page=1&pageSize=20&search=&status=&platformId=&sourceType=&applicationDateFrom=&applicationDateTo=&sort=newest` — paginated list using `PagedResult<T>`.
- `GET /api/applications/{id}` — details.
- `PUT /api/applications/{id}/status` — change status; records `StatusSource=Manual` and update time.
- `PUT /api/applications/{id}/notes` — update or clear notes.
- `DELETE /api/applications/{id}` — delete the caller's application.
- `GET /api/applications/stats` — caller-only total, accepted, under-review, and rejected counts.

Statuses are `UnderReview`, `Accepted`, and `Rejected`. Page size is limited to 1–100.

## 4. Swagger testing
Authenticate first. Record an application for a seeded active opportunity:

```http
POST /api/applications
Content-Type: application/json

{
  "opportunityId": 1,
  "applicationDate": "2026-11-29T10:00:00Z",
  "submittedProposal": "Proposal text the user has reviewed.",
  "status": "UnderReview",
  "notes": "Follow up next week."
}
```

Record a manual application (replace `platformId` with an existing platform ID):

```http
POST /api/applications/manual
Content-Type: application/json

{
  "platformId": 1,
  "opportunityId": null,
  "projectTitle": "External sample project",
  "projectDescription": "Project summary recorded by the user.",
  "projectUrl": "https://example.com/project",
  "applicationDate": "2026-11-29T10:00:00Z",
  "budgetMin": 500,
  "budgetMax": 1000,
  "currency": "USD",
  "budgetType": "Fixed",
  "submittedProposal": "The exact proposal submitted by the user.",
  "status": "UnderReview",
  "notes": "Applied directly on the platform."
}
```

Then test `GET /api/applications?page=1&pageSize=20`, `GET /api/applications/{id}`, `GET /api/applications/stats`, `PUT /api/applications/{id}/status` with `{"status":"Accepted"}`, `PUT /api/applications/{id}/notes` with `{"notes":"Updated note."}`, and `DELETE /api/applications/{id}`.

## 5. Spec comparison and differences
- The spec defines operations but does not specify HTTP routes or request/response DTO field shapes. This implementation uses the existing `/api` route convention and `/api/applications`, with `/manual`, `/{id}/status`, and `/{id}/notes` subroutes.
- The spec's suggested entity fields are represented, including nullable `OpportunityId`, platform reference, snapshots, `Status`, `StatusSource`, dates, notes, and audit timestamps. `SourceType` is added to identify `SubmittedThroughFreelanceRadar` vs `ExternalManualEntry` vs `AuthorizedPlatformIntegration`.
- `ProjectDescriptionSnapshot` is an additional snapshot field to fulfill the details requirement and preserve project context if the source opportunity changes or disappears.
- DTOs use readable names such as `projectTitle` and `submittedProposal` while storage names explicitly identify snapshots (`ProjectTitleSnapshot`, `SubmittedProposalSnapshot`). `UserId` is not accepted in request bodies.
- Manual creation requires a project title, HTTP(S) project link, application date, platform, proposal text, and status; budgets and budget type remain optional. It may omit `opportunityId` when no match exists.
- There is no authorized platform submission/sync in this group. Status updates are therefore manual only; silence is never turned into rejection.

## 6. Risks and assumptions
- Creating from `/api/applications` is a record of the user's application, not a call to submit externally.
- Linked-opportunity creation requires the opportunity to be active; manual records can retain an optional association to an inactive opportunity.
- Status values are restricted to the three initial statuses in the spec.
- Application deletion is permitted for the owning user; all read/update/delete queries filter by the JWT user ID.
- `dotnet build` passes and `dotnet ef migrations has-pending-model-changes` reports no model changes. The migration remains unapplied.

## 7. Next step
Wait for approval before beginning Preferences.

## Applications follow-up — 2026-11-29
- Both application creation endpoints now return 409 Conflict with `An application for this opportunity already exists.` when the authenticated user already has an application linked to that opportunity. Manual entries without an `opportunityId` are unaffected.
- Status and notes updates explicitly set `UpdatedAt`. `LastStatusUpdateAt` and `StatusSource` change only when the status value actually changes.
- No schema changes or migration were needed.
- Follow-up commit: `7da8f51 fix(applications): reject duplicate opportunity entries`
