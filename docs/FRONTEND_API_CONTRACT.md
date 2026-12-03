# Frontend API contract (code-verified)

This document describes the ASP.NET Core endpoints and DTOs currently in source. It is not a restatement of the product spec. Routes and DTOs were checked in `Program.cs`, endpoint files, DTO definitions, helpers, models and regression tests. JSON uses ASP.NET Core's web defaults (camelCase property names); enum-backed values are generally represented as strings by the endpoint DTOs.

**Status meanings:** Implemented = route and handler exist; In Progress = route exists but the capability is only partial or explicitly unavailable; Planned = no implemented route; Unsupported = code explicitly reports that the capability is unsupported. An endpoint can be Implemented while a platform integration or AI provider is unavailable.

## Route prefix and global behavior

`Program.cs` creates `api = app.MapGroup("/api")` and maps catalog, platforms, opportunities, saved opportunities, applications, preferences, matching, intelligence, prioritization, proposals, assistant, dashboard, profile and experience endpoints into it. These routes therefore have the `/api` prefix.

The following are mapped directly on `app`, outside that group:

| Actual route(s) | Reason |
|---|---|
| `/api/auth/*` | `AuthEndpoints` declares the literal group `"api/auth"` and is mapped directly. |
| `/api/cv/*` | `CvEndpoints` declares the literal group `"/api/cv"` and is mapped directly. CV analysis routes are in that group. |
| `/profile/me/educations/*`, `/profile/me/certifications/*`, `/profile/me/languages/*` | Endpoint groups are mapped directly in `Program.cs`. |
| `/tracks/*`, `/profile/me/tracks/*` | Track groups are mapped directly in `Program.cs`. |
| `/health` | Direct health handler. |
| `/`, `/openapi/v1.json`, `/scalar/v1` | Development-only redirect/OpenAPI/Scalar routes, not application API operations. |

Do not add `/api` to the root-mapped profile subsections or track endpoints. Conversely, do not omit it from API-group routes. Create `Location` headers follow the actual route: experience uses `/api/profile/...`; education, certifications, languages, and tracks use their root-mapped paths without `/api`.

All protected JSON endpoints use the configured JWT bearer authentication; send `Authorization: Bearer <token>`. `AuthenticatedUser` requires authentication, not a particular role. `/api/users/` additionally requires role `Admin`. Public endpoints are explicitly identified below. `401` responses produced by authentication/authorization middleware can be empty; handler-generated errors use the formats below.

### Error body formats

* **Validation (`400`)**: ASP.NET Core `ValidationProblemDetails`, normally `application/problem+json`: `{ "type": "...", "title": "...", "status": 400, "errors": { "<field>": ["..."] }, "traceId": "..." }`. `FieldErrors` creates the `errors` dictionary. Keys are camelCase request/query names; collection paths may include indices, for example `skills[0].skillId`.
* **Problem (`4xx/5xx`)**: `ProblemDetails`, normally `{ "type": "...", "title": "...", "status": n, "detail": "...", "instance": "..." }`; optional members/extensions are omitted when not set. Individual endpoints often set only `status` and `title`. AI provider problems additionally set `providerStatus` and `detail`.
* **Global exception (`400`/`500`)**: `{ "type": "...", "title": "Bad Request" | "Server Error", "status": n, "detail": "...", "instance": "<path>", "traceId": "..." }`. Internal exception details are not returned for `500`.
* Some `Results.Unauthorized()` responses are bodyless. Never assume every `401` has a Problem Details body.

## Endpoint index by frontend area

The count is the number of HTTP method + route combinations, not the number of handler functions. The associated screen names are suggested frontend destinations, not server metadata. Every route listed in the index is **Implemented** except the five CV analysis routes (`POST/GET/PUT /api/cv/analysis`, `POST /api/cv/analysis/confirm`, `/discard`), which are **In Progress** because analysis start is currently an empty draft, not extraction. Planned/unsupported feature groups are separated below.

| Area (count) | Frontend screen | Endpoints |
|---|---|---|
| Auth (8) | Sign up, sign in, verify email, forgot/reset password | `POST /api/auth/register`, `/login`, `/verify-email`, `/resend-verification`, `/forgot-password`, `/reset-password`, `/refresh`, `/logout` |
| Profile (4) | Profile editor and profile overview | `GET/PUT /api/profile/me/`; `PUT /api/profile/me/categories`; `PUT /api/profile/me/skills` |
| Skills (3) | Skills picker/catalog and profile skill editor | `GET /api/skills`, `/api/skills/catalog`; profile `PUT /api/profile/me/skills` |
| Experience (4) | Work history editor | `GET/POST /api/profile/me/experiences/`; `PUT/DELETE /api/profile/me/experiences/{id}` |
| Portfolio (4) | Portfolio editor | `GET/POST /api/profile/me/portfolios/`; `PUT/DELETE /api/profile/me/portfolios/{id}` |
| Education (4) | Education editor | `GET/POST /profile/me/educations/`; `PUT/DELETE /profile/me/educations/{id}` |
| Certifications (4) | Certifications editor | `GET/POST /profile/me/certifications/`; `PUT/DELETE /profile/me/certifications/{id}` |
| Languages (4) | Languages editor | `GET/POST /profile/me/languages/`; `PUT/DELETE /profile/me/languages/{id}` |
| Tracks (5) | Track catalog and profile track editor | `GET /tracks/`; `GET/POST /profile/me/tracks/`; `PUT/DELETE /profile/me/tracks/{trackId}` |
| CV (9) | CV upload, preview, analysis review | Upload/get/delete and download: **Implemented**. `POST/GET/PUT /api/cv/analysis`, `POST /api/cv/analysis/confirm`, `/discard`: **In Progress**. |
| Platforms (2) | Platform directory and account connections | `GET /api/platforms/`; `GET /api/profile/me/platform-connections/` |
| Opportunities (7) | Opportunity search, feed and detail | `GET /api/opportunities/`, `/recommended`, `/new`, `/stats`, `/{id}`, `/{id}/skills`, `/{id}/source` |
| Saved (4) | Saved opportunities | `GET/POST /api/saved-opportunities/`; `GET /api/saved-opportunities/{opportunityId}/status`; `DELETE /api/saved-opportunities/{opportunityId}` |
| Applications (8) | Application tracker | `GET/POST /api/applications/`; `POST /api/applications/manual`; `GET /api/applications/stats`; `GET /api/applications/{id}`; `PUT /api/applications/{id}/status`, `/notes`; `DELETE /api/applications/{id}` |
| Preferences (2) | Account preferences | `GET/PUT /api/preferences/` |
| Matching (3) | Match feed and match detail | `GET/POST /api/matching/`, `/api/matching/refresh`; `GET /api/matching/{opportunityId}` |
| Intelligence (3) | Opportunity score/client intelligence panels | `GET /api/intelligence/opportunities/{opportunityId}/score`, `/factors`, `/client` |
| Prioritization (2) | Prioritized opportunity list/detail | `GET /api/opportunities/prioritized`; `GET /api/opportunities/{opportunityId}/priority` |
| Proposals (6) | Proposal generator and version editor | `POST /api/proposals/generate`; `GET /api/proposals/{proposalId}`, `/versions`; `PUT /api/proposals/{proposalId}`; `POST /api/proposals/{proposalId}/regenerate`, `/save` |
| Assistant (5) | Assistant conversations | `POST/GET /api/assistant/conversations/`; `GET/POST /api/assistant/conversations/{conversationId}/messages`; `DELETE /api/assistant/conversations/{conversationId}` |
| Dashboard (1) | Dashboard | `GET /api/dashboard/` |

Additional implemented routes outside the requested area grouping: public `GET /api/categories`; authenticated `GET /api/users/me`; Admin-only `GET /api/users/`; and `GET /health`.

## Endpoint operation details

Unless stated otherwise, request/response field definitions are in **DTO and enum reference**. Dates are ISO-8601 JSON strings (`DateOnly`: `YYYY-MM-DD`; `DateTime`: ISO timestamp, UTC values are emitted by the server). For all list endpoints below, page arguments are query parameters, not request-body fields. No endpoint in this API declares an `Idempotency-Key` contract.

JSON writes use `Content-Type: application/json`; JSON responses use `Accept: application/json`. Protected endpoints require `Authorization: Bearer <access-jwt>`. GET and DELETE operations listed with no body do not require a JSON request body. CV upload uses `multipart/form-data` and the `file` field described in the CV table.

### Auth

| Method and URL | Auth / headers | Request | Success response | Errors and behavior |
|---|---|---|---|---|
| `POST /api/auth/register` | Public; `Content-Type: application/json` | `RegisterRequest`: `fullName` (string, required 2–100 trimmed chars), `email` (string, required valid email, max 254; local part max 64), `password` (string, required 8–128, uppercase/lowercase/digit/special, must not contain email local part), `country` (string/null, max 100). | `200`, `{ id: UUID, email, fullName, isEmailVerified: boolean, isProfileCompleted: boolean, profileCompletionPercentage: integer }`. Sends verification email. | `400` validation with keys `fullName`, `email`, `password`, `country`; `409` duplicate email ProblemDetails. |
| `POST /api/auth/login` | Public; JSON | `LoginRequest`: `email`, `password` strings (both nullable in CLR DTO; no field validation before lookup). | `200`, `{ token: string, expiresAt: timestamp, refreshToken: string, refreshTokenExpiresAt: timestamp }`. | `401` invalid credentials ProblemDetails; `403` inactive account ProblemDetails. Unverified email is not rejected by this handler. |
| `POST /api/auth/verify-email` | Public; JSON | `{ token: string }` | `200`, `{ message: "Email verified." }` | `400` invalid/missing/expired/used token ProblemDetails. |
| `POST /api/auth/resend-verification` | Public; JSON | `{ email: string }` | `200`, generic `{ message: "If the account exists and is not verified, an email was sent." }` | No field-level validation; generic success even if absent/ineligible. |
| `POST /api/auth/forgot-password` | Public; JSON | `{ email: string }` | `200`, generic `{ message: "If the account exists, a reset email was sent." }` | No field-level validation; generic success for absent users. |
| `POST /api/auth/reset-password` | Public; JSON | `{ token: string, newPassword: string }`; token required; password rules match registration; password must not contain email local part. | `200`, `{ message: "Password has been reset." }`; revokes all active refresh tokens for that user. | `400` ValidationProblem keys `token`/`newPassword`, or invalid/expired token ProblemDetails. |
| `POST /api/auth/refresh` | Public; JSON | `{ refreshToken: string }` | `200`, same token/expiry object shape as login; refresh token rotates and old token is revoked. | `401` ProblemDetails title `Invalid refresh token.` for absent, unknown, revoked, expired, or inactive-user token. Reuse of a revoked token revokes remaining active tokens for that user. |
| `POST /api/auth/logout` | Authenticated user; `Authorization: Bearer ...`; JSON | `{ refreshToken: string }` (the handler accepts a missing/blank token) | `200`, `{ message: "Logged out." }`; revokes the matching unrevoked refresh token if found. | Missing/unknown token still returns success; requires a valid access token. A token belonging to another user is not revoked and is indistinguishable from an unknown token. |

**Auth examples**

```http
POST /api/auth/login
Content-Type: application/json

{"email":"alex@example.test","password":"<password>"}
```

```json
{"token":"<access-jwt>","expiresAt":"2026-12-03T13:00:00Z","refreshToken":"<opaque-token>","refreshTokenExpiresAt":"2026-12-10T12:00:00Z"}
```

### Profile and skills

| Method and URL | Auth | Request/query | Success | Errors |
|---|---|---|---|---|
| `GET /api/profile/me/` | Authenticated user | None | `200 ProfileResponse`; embeds categories, skills, experiences, portfolios, education, certifications, languages and tracks as arrays. These embedded arrays are not paginated. | `401`; `404` profile-not-found ProblemDetails if no profile row. |
| `PUT /api/profile/me/` | Authenticated user | `UpsertProfileRequest` (all properties nullable at DTO boundary; `fullName` is semantically required). | `201 ProfileResponse` when created; `200 ProfileResponse` when updated. | `400` validation keys match request properties; `401`; `409` profile already exists on insert race. |
| `PUT /api/profile/me/categories` | Authenticated user | `{ categoryIds: integer[] }`; required (send `[]` to clear), max 20, unique IDs, all catalog IDs must exist. | `200 CategoryResponse[]` | `400` key `categoryIds`; `401`. Repeating same set is effectively idempotent. |
| `GET /api/categories` | Public | None | `200 CategoryResponse[]`, ordered by ID. | No handler-specific errors. |
| `GET /api/skills?categoryId={id}` | Public | Optional integer `categoryId`; filters by category when supplied; order by skill name. No pagination. | `200 SkillResponse[]` | No handler-specific validation/error for invalid category IDs (empty list if no match). |
| `GET /api/skills/catalog` | Public | None; category order by ID, skills by name. No pagination. | `200 CatalogGroup[]` | No handler-specific errors. |
| `PUT /api/profile/me/skills` | Authenticated user | `{ skills: [{ skillId: integer, level: string/null, yearsOfExperience: number/null }] }`; `skills` required (send `[]` to clear), max 100, unique IDs, known active skills. Level accepts `SkillLevel`; years 0–60, at most 1 decimal. | `200 ProfileSkillResponse[]`, sorted by skill name. | `400` keys `skills`, indexed `skills[i]`, `.skillId`, `.level`, `.yearsOfExperience`; `401`. Set-replacement operation; repeating same set is effectively idempotent. |

`UpsertProfileRequest`: `fullName` string required, trimmed 1–100 by helper (the handler does not add a 2-character minimum); optional nullable strings `headline`≤150, `bio`≤2000, `country`/`city`/`timeZone`≤100, `phoneNumber`≤30, `additionalEmail`≤200 valid email, `linkedInUrl`/`gitHubUrl`/`portfolioWebsiteUrl` valid absolute HTTP(S) URLs ≤500; optional nullable decimal `yearsOfExperience` 0–60, ≤1 fractional digit; nullable string enums `experienceLevel`, `availability`, `preferredWorkType`; nullable decimals `preferredBudgetMin/Max` non-negative, ≤2 decimals, below 10^16; nullable `preferredCurrency` 3 uppercase English letters (required when either budget value supplied); nullable `preferredBudgetType`, defaulted to `Any` when omitted/invalid-null. Exact allowed enum values are in the enum table.

### Profile subsections: work history and credentials

All entries below are user-scoped. A missing ID and another user's ID both return `404` rather than `403`. `401` means no valid authenticated principal. `POST` returns `201`, `PUT` returns `200`, successful `DELETE` returns empty `204`.

| Area / URL and method | Request body | `GET` list / response | Validation, limits and other errors |
|---|---|---|---|
| Experience: `GET/POST /api/profile/me/experiences/`; `PUT/DELETE /api/profile/me/experiences/{id}` | `ExperienceRequest`: `jobTitle` required string ≤150; `companyOrClient` optional/null string ≤150; `startDate` required date; `endDate` optional/null date and not before start; `description` optional/null ≤2000. | `GET` returns `200 PagedResult<ExperienceResponse>`, start date descending then ID descending; response item `{id, jobTitle, companyOrClient?, startDate, endDate?, description?}`. `POST` returns `201 ExperienceResponse` with `Location: /api/profile/me/experiences/{id}`. | `GET`: `page=1`, `pageSize=20`, max 100; invalid page values return the shared validation errors. Create cap 50/user (`400` field key `experiences`). Invalid fields `400`; missing/foreign item `404`; `401`. |
| Portfolio: `GET/POST /api/profile/me/portfolios/`; `PUT/DELETE /api/profile/me/portfolios/{id}` | `PortfolioRequest`: `projectName` required ≤150; optional/null `description`≤2000, `role`≤100, `technologies`≤500, `projectUrl` and `imageUrl` valid absolute HTTP(S) URLs ≤500, `completedAt` nullable date. | `200 PortfolioPageResponse`, sorted `completedAt` descending then ID descending. | `page=1`, `pageSize=20`, max 100. Create cap 50/user. `400` validation/page error; `404` foreign/missing; `401`. |
| Education: `GET/POST /profile/me/educations/`; `PUT/DELETE /profile/me/educations/{id}` | `EducationRequest`: required `institution`≤200 and `degree`≤150; optional/null `fieldOfStudy`≤150, `startDate`, `graduationDate`, `description`≤2000; graduation date cannot precede start. | `200 PagedResult<EducationResponse>`, graduation date descending then ID descending. `POST` returns `201` with `Location: /profile/me/educations/{id}`. | `page=1`, `pageSize=20`, max 100. Create cap 30/user. `400`, `404`, `401`. |
| Certifications: `GET/POST /profile/me/certifications/`; `PUT/DELETE /profile/me/certifications/{id}` | `CertificationRequest`: required `certificateName`≤200; optional/null `issuingOrganization`≤200, `issueDate`, `expiryDate`, `credentialId`≤100, `credentialUrl` valid HTTP(S) URL≤500; expiry cannot precede issue. | `200 PagedResult<CertificationResponse>`, issue date descending then ID descending. `POST` returns `201` with `Location: /profile/me/certifications/{id}`. | `page=1`, `pageSize=20`, max 100. Create cap 50/user. `400`, `404`, `401`. |
| Languages: `GET/POST /profile/me/languages/`; `PUT/DELETE /profile/me/languages/{id}` | `LanguageRequest`: required `language`≤50; required `proficiencyLevel` exact `LanguageProficiency` enum. | `200 PagedResult<LanguageResponse>`, ID ascending. `POST` returns `201` with `Location: /profile/me/languages/{id}`. | `page=1`, `pageSize=20`, max 100. Cap 20/user; duplicate language (case-insensitive) `409`; `400`, `404`, `401`. |
| Track catalog: `GET /tracks/` | None. | `200 PagedResult<ProfessionalTrackResponse>`, name ascending. | `page=1`, `pageSize=20`, max 100; invalid page `400`; authenticated. |
| User tracks: `GET/POST /profile/me/tracks/`; `PUT/DELETE /profile/me/tracks/{trackId}` | Add `{trackId: integer, experienceLevel: string}`; update `{experienceLevel: string}`. Exact values accepted: `Junior`, `Mid-Level`, `Senior`, `Expert` (case-sensitive). | `200 PagedResult<UserTrackResponse>`, track name ascending. Response uses `experienceLevel`, with `Mid` mapped to `Mid-Level`. `POST` returns `201` with `Location: /profile/me/tracks/{trackId}`. | `page=1`, `pageSize=20`, max 100. Unknown track add uses `400` field error `trackId`; duplicate add `409`; missing/foreign track update/delete `404`; invalid body `400`; `401`. |

`PagedResult<T>` response is `{items: T[], page: integer, pageSize: integer, totalCount: integer, totalPages: integer, hasNextPage: boolean, hasPreviousPage: boolean}`. `PortfolioPageResponse` has the same properties. Empty lists have `totalPages: 0`; `hasPreviousPage` is false unless page > 1 and totalCount > 0. No sorting query is accepted on these lists; ordering is fixed as specified above.

**Profile example**

```http
POST /api/profile/me/experiences/
Authorization: Bearer <access-jwt>
Content-Type: application/json

{"jobTitle":"Backend Engineer","companyOrClient":"Example Studio","startDate":"2022-01-01","endDate":null,"description":"Built and maintained API services."}
```

### CV

All `/api/cv` routes require authentication. The upload field is exactly `file`; use `multipart/form-data` and allow the HTTP client to generate the boundary. Accepted filename extensions and stored media types: `.pdf` / `application/pdf`; `.docx` / `application/vnd.openxmlformats-officedocument.wordprocessingml.document`. Maximum is 5 MiB (`5 * 1024 * 1024` bytes). The server checks filename extension and leading file signature; it does not trust a client-supplied media type alone. A new upload removes the user's previous CV records/files and creates a fresh pending analysis.

| Method and URL | Request | Success | Errors |
|---|---|---|---|
| `POST /api/cv/` | Multipart field `file` (one non-empty file) | `200` `{id, fileName, contentType, sizeBytes, uploadedAt, analysis}`; `analysis` may be null or `{status, completedAt?, confirmedAt?}`. | `400` ProblemDetails for missing/empty, >5 MiB, unsupported extension, invalid signature, or extension/signature mismatch; `401`. |
| `GET /api/cv/` | None | `200` same upload DTO for latest CV. | `404` ProblemDetails if no CV; `401`. |
| `GET /api/cv/file` | None | `200` binary file, stored content-type and original filename in content-disposition. | `404` if no record/file; `401`. |
| `DELETE /api/cv/` | None | `204` empty; deletes CV, analysis and stored file. | `404` when no CV; `401`. |
| `POST /api/cv/analysis` — **In Progress** | No body | `200` analysis object `{status, extractedData, errorMessage, completedAt, confirmedAt}`; currently sets a blank draft to Completed rather than invoking extraction. | `404` no CV analysis; `409` already Processing or Confirmed; `401`. |
| `GET /api/cv/analysis` — **In Progress** | None | `200` same analysis object. | `404` no CV analysis; `401`. |
| `PUT /api/cv/analysis` — **In Progress** | JSON object ≤100,000 characters, only keys `summary` (string/null) and arrays `tracks`, `skills`, `experiences`, `education`, `certifications`, `projects`; no nested item schema is validated here. | `200` same analysis object, `extractedData` is supplied JSON. | `400` invalid JSON shape/size; `404` no analysis; `409` status not Completed; `401`. |
| `POST /api/cv/analysis/confirm` — **In Progress** | No body | `200` same analysis object with `status: "Confirmed"`; string `summary` is saved to profile `bio`. | `404` no CV analysis or profile; `409` status not Completed; `401`. |
| `POST /api/cv/analysis/discard` — **In Progress** | No body | `200` analysis object with `status: "Discarded"` and `extractedData: null`. | `404` no CV analysis; `409` already Confirmed; `401`. |

### Platforms, opportunities and saved items

| Method and URL | Auth / request | Success response | Query, ordering and errors |
|---|---|---|---|
| `GET /api/platforms/` | Authenticated; no body | `200 PagedResult<PlatformResponse>`, enabled platforms only, name ascending. | `page=1`, `pageSize=20`, max 100. Invalid values `400`; `401`. |
| `GET /api/profile/me/platform-connections/` | Authenticated; no body | `200 PagedResult<PlatformConnectionResponse>`, caller's connections, platform name ascending. | `page=1`, `pageSize=20`, max 100. `400`; `401`. There are no create/connect/disconnect routes. |
| `GET /api/opportunities/` | Authenticated; no body | `200 PagedResult<OpportunitySummary>`, active opportunities. | `page=1`, `pageSize=20`, max 100. Filters/sorts below; validation `400`; `401` when `matchScoreMin`/`Max` requires current user ID. |
| `GET /api/opportunities/recommended` | **No handler-level auth check** despite being mapped under the authenticated `/api` group; it is therefore protected by group policy. No body. | `200 PagedResult<OpportunitySummary>`, active rows by publish date descending then ID descending. | `page=1`, `pageSize=20`, max 100; invalid `400`. |
| `GET /api/opportunities/new` | Same group auth; no body | `200 PagedResult<OpportunitySummary>`, active listings published in last 7 days, newest first. | `page=1`, `pageSize=20`, max 100; invalid `400`. |
| `GET /api/opportunities/stats` | Same group auth; no body | `200 OpportunityStats`; total active, last-seven-days count, lists grouped by platform/category. | No query. |
| `GET /api/opportunities/{id}` | Same group auth; no body | `200 OpportunityDetail` including skills. | `404` inactive/unknown; route constraint int; no explicit `id<=0` validation. |
| `GET /api/opportunities/{id}/skills` | Same group auth; no body | `200 PagedResult<OpportunitySkillResponse>`, skill name ascending. | `page=1`, `pageSize=20`, max 100. Unknown/inactive opportunity `404` (an existing opportunity with no skills returns empty page); invalid page `400`. |
| `GET /api/opportunities/{id}/source` | Same group auth; no body | `200 OpportunitySourceResponse`. | `404` inactive/unknown. |
| `GET /api/saved-opportunities/` | Authenticated; no body | `200 PagedResult<SavedOpportunityResponse>`, caller-owned saved items by `savedAt` descending then ID descending. | `page=1`, `pageSize=20`, max 100; invalid `400`; `401`. |
| `POST /api/saved-opportunities/` | JSON `{opportunityId: positive integer}` | `201 SavedOpportunityStatusResponse`; `Location: /api/saved-opportunities/{id}/status`. | `400` `opportunityId`; `404` inactive/unknown opportunity; duplicate save `409`; `401`. |
| `GET /api/saved-opportunities/{opportunityId}/status` | Authenticated; no body | `200 {opportunityId, isSaved, savedAt: timestamp/null, isActive}`. | Invalid positive ID `400`; unknown opportunity `404`; `401`. |
| `DELETE /api/saved-opportunities/{opportunityId}` | Authenticated; no body | `204` empty. | Invalid ID `400`; not saved/missing `404`; `401`. |

Opportunity list query parameters: `page` (1), `pageSize` (20, 1–100), `search` (optional, trimmed, max 200), `skillId`, `categoryId`, `platformId` (optional positive integers), `budgetType` (`Fixed`/`Hourly`), `budgetMin`, `budgetMax` (nonnegative monetary decimals, max 2 fractional digits, max `<10^16`; bounds may not be inverted), `currency` (optional three English letters; normalized uppercase), `experienceLevel` (`Junior`, `Mid`, `Senior`, `Expert`), `publishedFrom`, `publishedTo` (timestamps, ordered range), `matchScoreMin`, `matchScoreMax` (0–100, ordered), and `sort` (default `newest`; exact values `newest`, `title`, `budget-low`, `budget-high`). Match score filters are scoped to the authenticated user. Error keys correspond to these parameter names.

### Applications and preferences

| Method and URL | Request | Success | Errors/behavior |
|---|---|---|---|
| `GET /api/applications/` | Query: `page=1`, `pageSize=20` (max 100), `search`≤200, `status`, `platformId`, `sourceType`, `applicationDateFrom`, `applicationDateTo`, `sort` default `newest`; sort values `newest`, `oldest`, `title`, `status`. | `200 PagedResult<ApplicationResponse>`, caller-owned only. | `400` invalid paging/search/enum/platform/date/sort; `401`. |
| `POST /api/applications/` | `{opportunityId: integer, applicationDate?: timestamp/null, submittedProposal?: string/null ≤10000, status?: ApplicationStatus/null, notes?: string/null ≤2000}`; status defaults to `UnderReview`. | `201 ApplicationResponse`; snapshots opportunity details at creation. | `400` fields `opportunityId`, `submittedProposal`, `notes`, `status`; `404` inactive/unknown opportunity; one application per user/opportunity, duplicate `409`; `401`. |
| `POST /api/applications/manual` | `CreateManualApplicationRequest`: `platformId` required positive integer; `opportunityId` optional integer/null; `projectTitle` required≤300; `projectDescription` optional≤10000; `projectUrl` required valid HTTP(S)≤500; `applicationDate` required timestamp; `budgetMin`/`budgetMax` optional money with at least one; `currency` required if budget supplied, three English letters; `budgetType` optional `Fixed`/`Hourly`; `submittedProposal` required≤10000; `status` required `UnderReview`/`Accepted`/`Rejected`; `notes` optional≤2000. | `201 ApplicationResponse` | `400` keyed validation; `404` unknown platform/opportunity; linked opportunity platform mismatch `400` `platformId`; duplicate linked opportunity `409`; `401`. |
| `GET /api/applications/stats` | None | `200 ApplicationStats {totalApplied, accepted, underReview, rejected}` for caller. | `401`. |
| `GET /api/applications/{id}` | None | `200 ApplicationResponse` | Missing/foreign ID `404`; `401`. |
| `PUT /api/applications/{id}/status` | `{status: string}`; required `UnderReview`, `Accepted`, or `Rejected`. | `200 ApplicationResponse`; updates last status timestamp on actual change and sets source `Manual`. | `400 status`; missing/foreign `404`; `401`. |
| `PUT /api/applications/{id}/notes` | `{notes: string/null}`, optional max 2000; blank becomes null. | `200 ApplicationResponse`. | `400 notes` if too long; missing/foreign `404`; `401`. |
| `DELETE /api/applications/{id}` | None | `204` empty. | Missing/foreign `404`; `401`. |
| `GET /api/preferences/` | None | `200 UserPreferenceResponse`; returns defaults if not persisted. | `401`. |
| `PUT /api/preferences/` | All required: `language` (`English`/`Arabic`), `theme` (`Light`/`Dark`/`System`), `preferredBudgetType` (`Any`/`Fixed`/`Hourly`), and booleans `newMatchingOpportunities`, `strongMatches`, `applicationStatusUpdates`, `newInvitations`, `importantPlatformUpdates`, `reminders`. | `200 UserPreferenceResponse` | `400` keyed validation; `401`. Upsert-like behavior. |

### Matching, intelligence, prioritization and AI

| Method and URL | Auth / request | Success body | Errors |
|---|---|---|---|
| `GET /api/matching/` | Authenticated; `page=1`, `pageSize=20`, max 100. | `200 PagedResult<MatchAnalysisResponse>`; match score descending then opportunity ID; computes/stores missing cached matches. | `400` `page`/`pageSize`; `401`. |
| `POST /api/matching/refresh` | Authenticated; no body. | `200 {refreshedCount, refreshedAt}`. Recalculates caller's active opportunity matches and removes inactive ones. | `401`. |
| `GET /api/matching/{opportunityId}` | Authenticated; no body. | `200 MatchAnalysisResponse`. | Nonpositive ID `400` `opportunityId`; unknown/inactive `404`; `401`. |
| `GET /api/intelligence/opportunities/{opportunityId}/score` | Authenticated; no body. | `200 OpportunityIntelligenceResponse` (score 0–100, factors, coverage, summary and AI status). | Nonpositive ID `400`; unknown/inactive `404`; `401`. Provider failure is represented in `aiStatus` and deterministic summary remains; endpoint normally stays `200`. |
| `GET /api/intelligence/opportunities/{opportunityId}/factors` | Authenticated; no body. | `200 OpportunityFactorBreakdownResponse`. | `400`, `404`, `401`; provider behavior is shared with score. |
| `GET /api/intelligence/opportunities/{opportunityId}/client` | Authenticated; no body. | `200 ClientIntelligenceResponse`; client fields may all be null if no client record. | `400`, `404`, `401`; provider behavior shared with score. |
| `GET /api/opportunities/prioritized` | Authenticated; `page=1`, `pageSize=20`, max 100. | `200 PagedResult<PrioritizedOpportunityResponse>` (provided by service). | `400` invalid page; `401`. |
| `GET /api/opportunities/{opportunityId}/priority` | Authenticated; no body. | `200 PriorityExplanationResponse`. | Nonpositive ID `400`; unknown/inactive `404`; `401`. |
| `POST /api/proposals/generate` | Authenticated JSON `ProposalGenerateRequest`: `opportunityId` nullable integer, `generationId` nullable integer, `answers` nullable string map, `approveAnswers` nullable boolean, `additionalInstructions` nullable≤2000. For a new generation opportunity ID is required; answer continuation uses generation ID. | `200 ProposalGenerationResponse` (Completed or question/approval phase). | `400` request validation; `404` missing opportunity/generation; provider `429`, `502`, `503`, `504` ProblemDetails with `title`, `status`, `detail`, `providerStatus`; `401`. |
| `GET /api/proposals/{proposalId}` | Authenticated | `200 ProposalResponse`. | Foreign/missing `404`; `401`. |
| `GET /api/proposals/{proposalId}/versions` | Authenticated | `200 ProposalResponse[]`, version history. | Empty/missing/foreign `404`; `401`. |
| `PUT /api/proposals/{proposalId}` | `{content: string}` required, trimmed, max 10000. | `200 ProposalResponse` | `400 content`; missing/foreign `404`; `401`. |
| `POST /api/proposals/{proposalId}/regenerate` | `{additionalInstructions?: string/null}` max 2000. | `200 ProposalResponse[]` regenerated versions. | `400`; missing/foreign `404`; provider `429/502/503/504`; `401`. |
| `POST /api/proposals/{proposalId}/save` | No body. | `200 ProposalResponse` with saved status. | Missing/foreign `404`; `401`. |
| `POST /api/assistant/conversations/` | Authenticated JSON `{title?: string/null}`; trimmed max 200. | `201 AssistantConversationResponse` | `400` if creation service returns null; `400` title validation; `401`. |
| `GET /api/assistant/conversations/` | `page=1`, `pageSize=20`, max 100. | `200 PagedResult<AssistantConversationResponse>` | `400` page; `401`. |
| `GET /api/assistant/conversations/{conversationId}/messages` | `page=1`, `pageSize=50`, max 100. | `200 PagedResult<AssistantMessageResponse>` | `400` conversationId/page; missing/foreign conversation `404`; `401`. |
| `POST /api/assistant/conversations/{conversationId}/messages` | `{content: string, opportunityId?: integer/null, proposalId?: integer/null}`; content required≤4000; optional IDs must be positive. | `200 AssistantMessageResponse` (assistant response; user and assistant messages are stored). | `400` keyed validation; missing/foreign conversation/opportunity/proposal `404`; provider `429/502/503/504` AI ProblemDetails; `401`. |
| `DELETE /api/assistant/conversations/{conversationId}` | No body. | `204` empty. | Missing/foreign conversation `404`; `401`. |
| `GET /api/dashboard/` | `recommendationsLimit=5`, allowed 1–20. | `200 DashboardResponse`; caller scoped. | `400 recommendationsLimit`; `401`. |

AI provider problem mapping for proposals and assistant: `ProviderTimeout`→504; `RateLimited`/`TokenOrUsageLimit`→429; `NotConfigured`/`ProviderUnavailable`→503; `InvalidResponse`/`ProviderRejectedRequest`→502. Error JSON is `application/problem+json` with `title: "AI provider request failed."`, `status`, `detail` and extension `providerStatus` (the failure enum string). Matching/intelligence do not use that mapping: intelligence returns deterministic output and failure label in `aiStatus`; matching and prioritization are deterministic code paths.

### Other user routes

| Method and URL | Auth / request | Success | Errors |
|---|---|---|---|
| `GET /api/users/me` | Authenticated user | `200 {id: UUID, email: string, role: string}` | `401` invalid principal; `404` user row absent. |
| `GET /api/users/` | `Admin` role only | `200` array of `{id, email, role}` for all users. | `401` unauthenticated; `403` authenticated without Admin role. |
| `GET /health` | Public | `200 {status: "healthy"}` | No handler-specific errors. |

## Pagination, sorting and filtering quick reference

* Paginated lists generally default to `page=1`, `pageSize=20`, maximum 100, unless stated: assistant messages default pageSize 50. Portfolio uses `PortfolioPageResponse`; others use `PagedResult<T>`.
* Fixed server order: categories ID; skills name; track catalog/name; user tracks name; experiences start date descending; portfolio completion date descending/ID descending; education graduation date descending/ID descending; certifications issue date descending/ID descending; languages ID; platforms name; platform connections platform name; opportunities newest; skills-per-opportunity skill name; saved items saved time descending/ID descending; applications date descending/ID descending; matches score descending/ID; assistant/message order comes from the service.
* Explicit caller sorting: opportunities `sort=newest|title|budget-low|budget-high`; applications `sort=newest|oldest|title|status`.
* Explicit filters: skills `categoryId`; opportunities `search, skillId, categoryId, platformId, budgetType, budgetMin, budgetMax, currency, experienceLevel, publishedFrom, publishedTo, matchScoreMin, matchScoreMax`; applications `search, status, platformId, sourceType, applicationDateFrom, applicationDateTo`. No other endpoint accepts sort/filter parameters.
* Not paginated: public categories/skills/skill catalog; profile `categories` and `skills` replacement responses; profile aggregate arrays (including embedded `experiences`); application stats; opportunity stats; proposal version list; category/skill arrays nested in catalog DTOs; dashboard recommendations (bounded by `recommendationsLimit`); matching refresh summary. The standalone Experience list is paginated; its embedded profile array remains unchanged.

## DTO and enum reference

The following are exposed contracts or request models. Properties shown with `?` can be null; other response members are non-null according to the C# DTO. JSON names are camelCase. A `?` on a request property means CLR nullable, not necessarily semantically optional; endpoint-specific requirements above take precedence.

### Auth and profile DTOs

* `RegisterRequest`: `fullName?: string`, `email?: string`, `password?: string`, `country?: string`.
* `LoginRequest`: `email?: string`, `password?: string`.
* `VerifyEmailRequest`: `token?: string`; `ResendVerificationRequest`/`ForgotPasswordRequest`: `email?: string`; `ResetPasswordRequest`: `token?: string`, `newPassword?: string`; `RefreshRequest`/logout body: `refreshToken?: string`.
* `LogoutRequest` is also declared as `{refreshToken?: string}` but the logout endpoint binds the same shape using `RefreshRequest`. `ConfirmCvRequest` is declared as `{data?: ExtractedProfileData}` but no current CV route binds that DTO.
* `UpsertProfileRequest`: `fullName?, headline?, bio?, country?, city?, timeZone?, phoneNumber?, additionalEmail?, linkedInUrl?, gitHubUrl?, portfolioWebsiteUrl?: string`; `yearsOfExperience?, preferredBudgetMin?, preferredBudgetMax?: number`; `experienceLevel?, availability?, preferredWorkType?, preferredCurrency?, preferredBudgetType?: string`.
* `SetCategoriesRequest`: `categoryIds?: integer[]`. `SetSkillsRequest`: `skills?: SkillInput[]`; `SkillInput`: `skillId: integer`, `level?: string`, `yearsOfExperience?: number`.
* `ExperienceRequest`: `jobTitle?, companyOrClient?: string`, `startDate?, endDate?: date`, `description?: string`. `ExperienceResponse`: `id: integer`, `jobTitle: string`, `companyOrClient?: string`, `startDate: date`, `endDate?: date`, `description?: string`.
* `PortfolioRequest`: `projectName?, description?, role?, technologies?, projectUrl?, imageUrl?: string`, `completedAt?: date`. `PortfolioResponse`: `id`, `projectName`, nullable `description`, `role`, `technologies`, `projectUrl`, `imageUrl`, nullable `completedAt`, `createdAt`, `updatedAt`. `PortfolioPageResponse`: `items: PortfolioResponse[]`, `page`, `pageSize`, `totalCount`, `totalPages` integers, `hasNextPage`, `hasPreviousPage` booleans.
* `CategoryResponse`: `id: integer`, `name`, `slug: string`; `SkillSummary`: `id`, `name`; `SkillResponse`: `id`, `name`, `categories: CategoryResponse[]`; `CatalogGroup`: `category: CategoryResponse`, `skills: SkillSummary[]`; `ProfileSkillResponse`: `skillId: integer`, `name: string`, nullable `level: string`, nullable `yearsOfExperience: number`.
* `ProfileSectionsResponse`: booleans `personalInfo`, `skillsOrCv`, `experience`, `portfolio`, `workPreferences`, `educationOrCertifications`.
* `ProfileResponse`: `id: integer`, `fullName: string`; nullable strings `headline,bio,country,city,timeZone,phoneNumber,additionalEmail,linkedInUrl,gitHubUrl,portfolioWebsiteUrl,profilePhotoUrl`; nullable number `yearsOfExperience`; nullable strings `experienceLevel,availability,preferredWorkType`; nullable numbers `preferredBudgetMin,preferredBudgetMax`; nullable string `preferredCurrency`; string `preferredBudgetType`; arrays `categories: CategoryResponse[]`, `skills: ProfileSkillResponse[]`, `experiences: ExperienceResponse[]`, `portfolios: PortfolioResponse[]`, `educations: EducationResponse[]`, `certifications: CertificationResponse[]`, `languages: LanguageResponse[]`, `tracks: UserTrackResponse[]`; timestamps `createdAt,updatedAt`; integer `profileCompletionPercentage`; boolean `isProfileCompleted`; `completionSections: ProfileSectionsResponse`.
* `EducationRequest`: nullable `institution,degree,fieldOfStudy: string`, nullable `startDate,graduationDate: date`, nullable `description: string`. `EducationResponse`: integer `id`, strings `institution,degree`, nullable strings `fieldOfStudy,description`, nullable dates `startDate,graduationDate`, timestamps `createdAt,updatedAt`.
* `CertificationRequest`: nullable `certificateName,issuingOrganization: string`, nullable `issueDate,expiryDate: date`, nullable `credentialId,credentialUrl: string`. Response adds integer `id` and timestamps; required response `certificateName`, other properties keep their DTO nullability.
* `LanguageRequest`: nullable `language,proficiencyLevel: string`; response `id: integer`, `language,proficiencyLevel: string`.
* `ProfessionalTrackResponse`: `id: integer`, `name,slug: string`; `AddTrackRequest`: `trackId: integer`, nullable `experienceLevel: string`; `UpdateTrackRequest`: nullable `experienceLevel`; `UserTrackResponse`: `trackId: integer`, `name,slug,experienceLevel: string`.

### CV, opportunity and platform DTOs

* `CvFileResponse` (the upload/get anonymous object has equivalent but differently named `fileName`/`uploadedAt`): `id: integer`, `originalFileName,contentType: string`, `sizeBytes: integer`, `createdAt: timestamp`. Actual CV endpoint object: `id`, `fileName`, `contentType`, `sizeBytes`, `uploadedAt`, nullable `analysis: {status: string, completedAt?: timestamp, confirmedAt?: timestamp}`.
* `CvAnalysisResponse`: `status: string`, nullable `extractedData: ExtractedProfileData`, nullable `errorMessage: string`, nullable timestamps `completedAt,confirmedAt`. No `cvFileId` or `data` property is returned.
* `ExtractedProfileData`: nullable `summary: string` and nullable arrays `tracks`, `skills`, `experiences`, `education`, `certifications`, `projects`; array entries are arbitrary JSON values because the analysis update route validates only array shape, not item fields. Current draft uses all seven keys, with null summary and empty arrays.
* `OpportunitySummary`: `id: integer`; nullable `externalOpportunityId: string`, `platformId: integer`, `platformName/platformSlug: string`, `projectUrl: string`, `budgetMin/budgetMax: number`, `currency: string`, `experienceLevel: string`, `categoryId: integer`, `categoryName: string`, `clientId: integer`, `clientName: string`, `publishedAt: timestamp`; required `title: string`, `budgetType,sourceType,dataStatus: string`, `collectedAt,lastUpdatedAt: timestamp`, `isActive: boolean`.
* `OpportunityDetail`: same core fields plus required `description: string`, nullable `clientProfileUrl: string`, `skills: OpportunitySkillResponse[]`. Skill response: `skillId: integer`, `name: string`, `isRequired: boolean`, nullable `minimumLevel: string`.
* `OpportunitySourceResponse`: `sourceType: string`, `isOfficialPlatformData: boolean`, `collectedAt,lastUpdatedAt: timestamp`, `dataStatus: string`.
* `OpportunityStats`: `totalActive,publishedLast7Days: integer`, `byPlatform: OpportunityPlatformCount[]`, `byCategory: OpportunityCategoryCount[]`; each count has nullable ID, `name: string`, `count: integer`.
* `PlatformResponse`: `id: integer`, `name,displayName,slug: string`, nullable `logoUrl,description: string`, `integrationStatus: string`, `isEnabled,isOfficialIntegrationAvailable: boolean`. `PlatformConnectionResponse`: integer `id,platformId`, strings `platformName,platformDisplayName,platformSlug,connectionMethod,connectionStatus`, nullable `externalAccountReference: string`, nullable timestamps `lastSyncAt`, `lastError: string?`, required timestamps `createdAt,updatedAt`.
* `SaveOpportunityRequest`: `opportunityId: integer`; `SavedOpportunityResponse`: `id: integer`, `savedAt: timestamp`, `opportunity: OpportunitySummary`; status response: `opportunityId: integer`, `isSaved: boolean`, nullable `savedAt: timestamp`, `isActive: boolean`.

### Applications, preferences and AI DTOs

* `CreateApplicationRequest`: `opportunityId: integer`, nullable `applicationDate: timestamp`, nullable `submittedProposal,status,notes: string`. Manual request: `platformId: integer`, nullable `opportunityId: integer`, nullable strings `projectTitle,projectDescription,projectUrl`, nullable `applicationDate: timestamp`, nullable numbers `budgetMin,budgetMax`, nullable strings `currency,budgetType,submittedProposal,status,notes`.
* `ApplicationResponse`: `id: integer`; nullable integers `opportunityId,platformId`; nullable `platformName`; required `projectTitle`; nullable `projectDescription,projectUrl`; nullable numbers `budgetMin,budgetMax`; nullable strings `currency,budgetType`; timestamp `applicationDate`; nullable `submittedProposal`; strings `status,sourceType,statusSource`; timestamps `lastStatusUpdateAt,createdAt,updatedAt`; nullable `notes`. `ApplicationStats`: integers `totalApplied,accepted,underReview,rejected`.
* `UpdateApplicationStatusRequest`: nullable string `status`; `UpdateApplicationNotesRequest`: nullable string `notes`.
* `UpdateUserPreferenceRequest`: nullable strings `language,theme,preferredBudgetType`; nullable booleans `newMatchingOpportunities,strongMatches,applicationStatusUpdates,newInvitations,importantPlatformUpdates,reminders`. Response: those fields non-null, plus timestamp `updatedAt`.
* `MatchAnalysisResponse`: `opportunity: OpportunitySummary`, integer `score`, nullable integer sub-scores `skillsMatchScore,experienceMatchScore,categoryMatchScore,budgetMatchScore`, string arrays `relevantSkills,missingSkills,reasons`, `explanation: string`, `calculatedAt: timestamp`. `RefreshMatchingResponse`: `refreshedCount: integer`, `refreshedAt: timestamp`.
* Intelligence factor: `name: string`, `weight: integer`, nullable integer `score`, `isAvailable: boolean`, `reason: string`. Score response: `opportunityId,score,coveragePercentage: integer`, `rating,summary,aiStatus: string`, `isComplete: boolean`, `factors: factor[]`, `missingFactors: string[]`, `calculatedAt: timestamp`. Breakdown omits score/rating/summary/status/time. Client response includes integer `opportunityId`, nullable `clientId`, `displayName`, `rating`, `totalProjectsPosted`, `totalProjectsHired`, `hiringRate`, `paymentVerified`, `totalReviews`, factor array and summary.
* Prioritized item: `opportunity: OpportunitySummary`, integers `rank,priorityScore`, strings `priorityLabel,eligibilityStatus,applicationLimitStatus`, nullable integers `matchScore,opportunityScore,clientHistoryScore,budgetFairnessScore,projectClarityScore`, integer `opportunityScoreCoverage,coveragePercentage`, string arrays `recommendationReasons,missingInformation`. Priority explanation: `opportunityId,rank,priorityScore: integer`, `priorityLabel,eligibilityStatus,applicationLimitStatus: string`, `coveragePercentage: integer`, string arrays `recommendationReasons,missingInformation`, `factors: PrioritizationFactor[]`; factor shape matches intelligence factor.
* Proposal request/response shapes are documented per operation above. `ProposalQuestion`: `question,key: string`. `ProposalGenerationResponse`: integer `generationId`, `status: string`, question array, nullable string map `pendingAnswers`, proposal array. `ProposalResponse`: integer `id`, nullable integer `opportunityId`, integer `generationId`, strings `style,content,status`, integer `version`, boolean `isEdited`, timestamps `createdAt,updatedAt`.
* `SaveProposalRequest` is an empty record and is not bound by the save endpoint. `ProposalProviderOutput` is an internal provider JSON model (`mode: string`, `questions: ProposalQuestion[]`, `proposals: string-to-string map`), not a public request/response DTO.
* Assistant create request: nullable `title: string`; conversation response: `id: integer`, `title: string`, timestamps; send request: nullable `content: string`, nullable integer `opportunityId,proposalId`; message response: integer `id,conversationId`, strings `role,content`, nullable integers `relatedOpportunityId,relatedProposalId`, timestamp `createdAt`.
* Dashboard: `user` (`firstName,lastName,profilePhotoUrl` nullable strings, integer `profileCompletionPercentage`), `insights` (integer `newOpportunitiesCount,strongMatchesCount`), `recommendedOpportunities[]` (integer `opportunityId`, string `title,budgetType`, nullable `platformName,categoryName,currency`, nullable numeric budgets, nullable timestamp `publishedAt`, integer `matchScore`), integer `savedOpportunitiesCount`, `applicationSummary: ApplicationStats`, nullable `preferences: UserPreferenceResponse`.
* `PagedResult<T>`: `items: T[]`, integer `page,pageSize,totalCount,totalPages`, booleans `hasNextPage,hasPreviousPage`.

Enums accepted/returned as exact strings unless stated: `ExperienceLevel` `Junior|Mid|Senior|Expert` (track API uniquely accepts/returns `Mid-Level` for `Mid`); `SkillLevel` `Beginner|Intermediate|Advanced|Expert`; `PreferredBudgetType` `Any|Fixed|Hourly`; `Availability` `FullTime|PartTime|Weekends|NotAvailable`; `WorkType` `Any|Remote|Onsite|Hybrid`; `LanguageProficiency` `Basic|Conversational|Fluent|Native`; `CvAnalysisStatus` `Pending|Processing|Completed|Failed|Confirmed|Discarded`; `AccountStatus` `Active|Suspended|Deleted`; `PlatformIntegrationStatus` `OfficialIntegrationAvailable|AuthorizationRequired|LimitedAccess|ManualOnly|DemoOnly|Unsupported`; `PlatformConnectionMethod` `OfficialApiOauth|AuthorizedIntegration|ManualPlatformLink`; `PlatformConnectionStatus` `NotConnected|Connecting|UnderReview|Connected|LimitedAccess|ConnectionExpired|ConnectionError`; `OpportunityBudgetType` `Fixed|Hourly`; `OpportunitySourceType` `Live|Synced|Manual|Demo`; `OpportunityDataStatus` `Available|Stale|MissingData|PendingValidation`; `ApplicationStatus` `UnderReview|Accepted|Rejected`; `ApplicationSourceType` `SubmittedThroughFreelanceRadar|ExternalManualEntry|AuthorizedPlatformIntegration`; `ApplicationStatusSource` `Manual|AuthorizedPlatformSync`; `PreferenceTheme` `Light|Dark|System`; `PreferenceLanguage` `English|Arabic`; `ProposalStyle` `ShortDirect|CreativePersuasive|DetailedProfessional`; `ProposalStatus` `Draft|Saved|Superseded`; proposal generation `AwaitingAnswers|AwaitingApproval|Completed|Failed`; assistant role `User|Assistant`; prioritization labels `LowPriority|ConsiderPriority|StrongPriority|ExcellentPriority`, eligibility `Eligible|Ineligible|Unknown`, application-limit state `NotVerified|Available|LimitReached|Unknown`; AI provider status `NotConfigured|ProviderUnavailable|ProviderTimeout|RateLimited|TokenOrUsageLimit|InvalidResponse|ProviderRejectedRequest`.

## Current contract changes from regression work

These are current code/DTO names and shapes, not historical aliases:

| Contract surface | Current contract |
|---|---|
| Experience request and response | `jobTitle`, `companyOrClient`; model/database continue to use `Title`/`Company`. Validation keys use the new JSON field names. |
| Portfolio request/response | `projectName`, not `title`; includes `createdAt`, `updatedAt`; list uses full page metadata. |
| Track request/response | `experienceLevel`, not `level`; output maps internal `Mid` to `Mid-Level`. |
| Education and certifications | responses include `createdAt`, `updatedAt`; standalone list endpoints paginated. |
| Shared pagination | adds `totalPages`, `hasNextPage`, `hasPreviousPage` to page contracts. |
| Opportunity search | includes `matchScoreMin`, `matchScoreMax`; these filter cached score scoped to current user. |
| Applications/opportunities and other resource collections | page shape is `items,page,pageSize,totalCount,totalPages,hasNextPage,hasPreviousPage`; exact ordering is endpoint-specific above. |
| CV analysis | actual endpoint response key is `extractedData`; profile confirmation maps extracted `summary` string to profile `bio`. |

## Planned / unavailable capabilities

The route scan found no endpoint implementation for the following spec-described capabilities. Do not build UI calls against an assumed route:

* **Notifications:** no notification resource, list/unread count/read endpoints, or notification preferences processing. Preference booleans exist but no notification delivery route.
* **Proposal performance learning:** no feedback/performance learning endpoint or model-facing frontend contract.
* **Account settings:** no change-email, change-password (authenticated settings flow), profile-photo upload/update, or delete-account endpoint. Password reset is implemented separately.
* **Platform connect/disconnect and synchronization:** only read-only platform and current connection lists exist. No OAuth start/callback, connect/disconnect, sync, or credential management routes.
* **CV extraction provider:** upload and analysis state/review endpoints exist, but `POST /analysis` currently places an empty draft into `Completed`; no external extractor is invoked.
* **Catalog administration / dynamic writes:** catalog endpoints are read-only; there is no public skill/category/track mutation API.

Endpoints marked `Unsupported` in platform data can still return seeded catalog rows; no live integration is promised. Platform `IntegrationStatus` is data, not a frontend instruction to call an unimplemented connect API.

## Observed route and response inconsistencies / Open questions

* `GET /api/opportunities/recommended`, `/new`, `/stats`, `/{id}`, `/{id}/skills`, and `/{id}/source` are placed in a group requiring authorization, even though several handlers do not accept a principal. They are protected at group level; do not infer public access from handler signatures.
* Portfolio has a custom page response with proper page metadata; shared `PagedResult` is used elsewhere. Pagination is not universal; see list above.
* Swagger/OpenAPI is only mapped in Development (`/openapi/v1.json`, Scalar `/scalar/v1`). The OpenAPI document declares HTTP Bearer JWT security and marks endpoints with authorization metadata. Response and request schema detail remains endpoint-specific; do not assume every validation constraint, upload detail, enum or example is fully represented.
* The source does not specify a guaranteed AI response-time SLA, retry timing for frontend callers, or frontend token persistence policy. AI provider timeout is configuration-dependent (1–300 seconds, default 30 in options); request retry count is provider configuration, not a frontend contract.
* The registered email sender is `LoggingEmailSender`; no SMTP or email API sender is configured by `Program.cs`. Verification/reset delivery in a production frontend environment depends on replacing/configuring that service.
