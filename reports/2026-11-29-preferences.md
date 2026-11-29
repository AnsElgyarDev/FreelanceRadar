# Preferences P1 Report — 2026-11-29

## 1. What I did
Added per-user preference persistence for language, theme, preferred budget type, and the six notification categories in the spec. Authenticated users can read their own settings and replace them with validated values. There are no list endpoints in this group, so `PagedResult<T>` does not apply.

## 2. Files changed and commits
- Added `Models/UserPreference.cs`, preference enums, EF configuration, `AppDbContext` DbSet, and the one-to-one `User` navigation.
- Generated `Migrations/20261129112239_AddUserPreferences.cs` and updated the model snapshot. Migration is not applied.
- Added `Dtos/UserPreferenceDtos.cs`, `Endpoints/UserPreferenceEndpoints.cs`, and endpoint registration in `Program.cs`.

Commits:
- `820b98f feat(preferences): add user preferences entity`
- `20a99dc feat(preferences): add user preference endpoints`
- `5a5a1bc fix(preferences): return defaults when unset`

## 3. Endpoints added
Both endpoints require authentication and use the user ID from the JWT claim.

- `GET /api/preferences` — return the caller's saved preferences, or the default preferences if no record exists.
- `PUT /api/preferences` — create or replace the caller's preferences.

The PUT request requires exact enum strings: `language` (`English` or `Arabic`), `theme` (`Light`, `Dark`, or `System`), `preferredBudgetType` (`Any`, `Fixed`, or `Hourly`), and boolean values for `newMatchingOpportunities`, `strongMatches`, `applicationStatusUpdates`, `newInvitations`, `importantPlatformUpdates`, and `reminders`.

## 4. Swagger testing
Authenticate, then save preferences:

```http
PUT /api/preferences
Content-Type: application/json

{
  "language": "English",
  "theme": "System",
  "preferredBudgetType": "Any",
  "newMatchingOpportunities": true,
  "strongMatches": true,
  "applicationStatusUpdates": true,
  "newInvitations": true,
  "importantPlatformUpdates": true,
  "reminders": true
}
```

Call `GET /api/preferences` before saving anything to verify it returns the default values with status 200. Then call it again after PUT to read the saved values. Try an unsupported value such as `"theme": "Blue"` to verify validation returns 400.

## 5. Spec comparison and differences
- `docs/Spec.md` specifies `UserPreferences` with `UserId`, `Language`, `Theme`, `PreferredBudgetType`, notification preferences, and `UpdatedAt`. These are persisted; notification preferences are represented as six explicit boolean columns matching the notification categories in section 18.3.
- The spec requires `Light`, `Dark`, `System` themes and `English`, `Arabic` languages. These exact strings are used in input and output.
- The spec and P1 plan do not prescribe routes or request/response field shapes. Existing `/api` conventions are followed with `GET/PUT /api/preferences`; request and response DTOs expose named notification booleans rather than a nested opaque blob.
- There is no list endpoint; therefore no paged response is needed.
- Defaults for a newly-created record are `System`, `English`, `Any`, and all six notification categories enabled. These are implementation defaults, not values specified by the spec.
- GET returns default values (`System`, `English`, `Any`, and all notifications enabled) when no record exists. It builds the response in memory and does not create or save a database record.

## 6. Risks and assumptions
- Every PUT replaces the full preference set; omitted enum or notification fields are validation errors rather than silently retaining old values.
- Notification settings are persisted only; this does not add notification delivery or push infrastructure.
- User data is scoped by the current JWT ID; request DTOs do not accept `UserId`.
- Build passes and `dotnet ef migrations has-pending-model-changes` reports no model changes. This GET behavior change requires no migration; migration `20261129112239_AddUserPreferences` remains unapplied.
- Applications, Opportunities, and Saved were not modified.

## 7. Next step
Wait for approval before beginning Matching.
