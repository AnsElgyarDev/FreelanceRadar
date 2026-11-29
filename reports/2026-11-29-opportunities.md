# Opportunities P1 Report — 2026-11-29

## 1. What I did
Added the P1 Opportunities foundation: Client, Opportunity, and OpportunitySkill entities, EF relationships, demo seed data, migration files, DTOs, and authenticated discovery endpoints. All opportunity list endpoints use `PagedResult<T>`.

Demo data is explicitly marked `SourceType = Demo`; no demo record is presented as live, synced, or authorized marketplace data.

## 2. Files changed and commits
Files and migration:
- `Models/Client.cs`, `Models/Opportunity.cs`, `Models/OpportunitySkill.cs`, and opportunity enums
- Opportunity EF configurations and `DbContext` sets
- Demo clients, opportunities, and opportunity skills in `SeedData.cs`
- `Migrations/20261129084445_AddOpportunities.cs` and snapshot updates
- `Dtos/OpportunityDtos.cs`
- `Endpoints/OpportunityEndpoints.cs`
- `Program.cs` endpoint registration

Commits:
- `ba4df83 feat(opportunities): add entities seed and migration`
- `ed5342d feat(opportunities): add paged discovery endpoints`
- `10cf0cb fix(opportunities): stabilize seeded timestamps`

The migration was removed and regenerated as `20261129084445_AddOpportunities` with fixed seed timestamps. It was generated but not applied. `dotnet ef migrations has-pending-model-changes` reports: `No changes have been made to the model since the last migration.`

## 3. Endpoints added
All routes require authentication.

- `GET /api/opportunities?page=1&pageSize=20&search=&skillId=&categoryId=&platformId=&budgetType=&budgetMin=&budgetMax=&currency=&experienceLevel=&publishedFrom=&publishedTo=&sort=newest`
- `GET /api/opportunities/recommended?page=1&pageSize=20`
- `GET /api/opportunities/new?page=1&pageSize=20`
- `GET /api/opportunities/stats`
- `GET /api/opportunities/{id}`
- `GET /api/opportunities/{id}/skills?page=1&pageSize=20`
- `GET /api/opportunities/{id}/source`

List endpoints return `items`, `page`, `pageSize`, and `totalCount`. Supported `sort` values are `newest`, `title`, `budget-low`, and `budget-high`. Supported budget types and experience levels use exact enum strings such as `Fixed`, `Hourly`, `Junior`, `Mid`, `Senior`, and `Expert`.

## 4. Swagger testing
Authenticate first.

Test the list:

```text
GET /api/opportunities?page=1&pageSize=20
```

Test search and filters:

```text
GET /api/opportunities?search=api&categoryId=3&platformId=1&budgetType=Fixed&experienceLevel=Mid&page=1&pageSize=20
```

Test discovery and details:

```text
GET /api/opportunities/recommended?page=1&pageSize=20
GET /api/opportunities/new?page=1&pageSize=20
GET /api/opportunities/stats
GET /api/opportunities/1
GET /api/opportunities/1/skills?page=1&pageSize=20
GET /api/opportunities/1/source
```

## 5. Spec and route/field differences
- Existing code convention uses `/api/opportunities` rather than undocumented or controller-style paths; this is consistent with `/api/platforms` and `/api/profile`.
- The spec calls for `RequiredSkills`; the database uses `OpportunitySkill` relationships and details expose `skills` with `isRequired` and `minimumLevel`, avoiding text-only skill storage.
- The spec suggests `RequiredSkills`, `BudgetType`, `BudgetMin`, `BudgetMax`, `ExperienceLevel`, `SourceType`, `DataStatus`, `IsActive`, `Client`, and platform/category relations. These are represented directly, except a text-only `RequiredSkills` field is not duplicated.
- The spec mentions professional-track, match-score-range, live synchronization, and authorized data filters. These were not added because no opportunity-to-track mapping or `MatchResult` exists yet; implementing them now would create fabricated behavior.
- Source values follow `Live`, `Synced`, `Manual`, and `Demo`. Data status uses `Available`, `Stale`, `MissingData`, and `PendingValidation`.
- `/recommended` is currently newest-active opportunity data; it does not claim personalization or AI matching. Personalized ranking is deferred to the Matching P1 group.

## 6. Risks, assumptions, and uncertainty
- Seeded opportunities are synthetic and marked Demo.
- Seeded Client and Opportunity `CreatedAt` and `UpdatedAt` values are fixed at `2026-11-25 12:00 UTC` to keep snapshots deterministic.
- `New` means published within the last seven UTC days.
- No migration was applied.
- Page size is capped at 100.
- Budget, category, skill, platform, publication-date, and experience filters are backed by stored data.
- The existing test project may remain blocked by the unrelated `User.IsActive` reference in `TestInfra.cs`.

## 7. Next step
Do not proceed until approval. The next P1 group would be Saved Opportunities.
