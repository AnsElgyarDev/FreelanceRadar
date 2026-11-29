# Dashboard P1 Report — 2026-11-29

## 1. What I did
Added one authenticated dashboard summary endpoint. It reads profile completion, recent active opportunities, saved-opportunity and application counts, saved preferences, and the caller's existing match cache. It never calculates or refreshes matches and does not write to the database.

## 2. Files changed and commits
- Added `Dtos/DashboardDtos.cs`.
- Added `Endpoints/DashboardEndpoints.cs`.
- Registered the endpoint in `Program.cs`.
- No entity or EF model changes; no migration was needed.

Commits:
- `77ecfc4 feat(dashboard): add user dashboard summary endpoint`
- `f155344 fix(dashboard): return default preferences when unset`
- This report is committed separately.

## 3. Endpoint added
- `GET /api/dashboard?recommendationsLimit=5` — requires authentication and an active user. `recommendationsLimit` must be between 1 and 20.

The response contains the user's name/photo/profile completion, new-opportunity and strong-match counts, a bounded list of recommended active opportunities, saved-opportunity count, application status summary, and preferences. If no preference record exists, Dashboard returns the same System/English/Any and enabled-notifications defaults as `GET /api/preferences`, using a new in-memory `UserPreference`; it does not save a record. Recommended entries omit the opportunity description.

## 4. Swagger testing
Authorize with a user token and call:

```http
GET /api/dashboard
```

Set a recommendation limit:

```http
GET /api/dashboard?recommendationsLimit=10
```

Verify that an invalid limit returns 400:

```http
GET /api/dashboard?recommendationsLimit=21
```

With no profile, applications, saved opportunities, or cached matches, the endpoint returns zero counts, null names, default preferences, the account's current photo value, and an empty recommendations list.

## 5. Spec comparison and implementation choices
- `docs/Spec.md` §20 gives an illustrative dashboard response with user information, profile completion, new-opportunity and strong-match counts, recommendations, saved count, and application status summary. It explicitly allows adapting to existing DTOs/data. It lists no route or exact DTO shape; this implementation uses `GET /api/dashboard` and small dashboard-specific DTOs.
- Profile completion reuses `ProfileCompletion.Calculate`. First/last name are derived by splitting the existing `FreelancerProfile.FullName` at the first whitespace; a missing profile yields null names and zero completion. The photo comes from the authenticated user's account record.
- New opportunities follow the existing opportunity endpoint's definition: active opportunities published in the last seven days.
- Strong matches are cached rows with score >= 80 and an active opportunity. Recommended opportunities are the caller's highest-scored cached active matches, capped by the validated limit and tie-broken by opportunity ID.
- Dashboard only reads `MatchResults`; absent cache entries are not calculated or saved. The recommendation list can therefore be empty until matching has been populated by the Matching group's existing endpoints.
- Saved and application counts are filtered by the authenticated user. Application summary reuses the existing `ApplicationStats` response type.
- Preferences are returned when present. When absent, the endpoint maps a new in-memory `UserPreference` entity to the response, reusing entity defaults (System, English, Any, all six notification switches enabled) without database writes. The spec's illustrative `unreadNotificationsCount` is omitted because no notification data/entity exists in the current P1 implementation.
- No list endpoint is added, so `PagedResult<T>` is not needed; recommendations have an explicit maximum limit.

## 6. Risks, assumptions, and validation
- Dashboard reads current underlying counts but match results remain as fresh or stale as the Matching cache; the dashboard does not refresh them.
- `dotnet build` succeeded with zero warnings and errors.
- `dotnet ef migrations has-pending-model-changes` reported no model changes. No migration was created or applied.
- Applications, Matching, Opportunities, Saved, and Preferences endpoints/models were not changed. Nothing was pushed.

## 7. Next step
Wait for approval before any further P1 work.
