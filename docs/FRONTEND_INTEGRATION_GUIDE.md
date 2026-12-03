# Frontend integration guide

This guide is written against the routes and DTOs currently present in source. For the exhaustive operation list and field reference, see [FRONTEND_API_CONTRACT.md](./FRONTEND_API_CONTRACT.md). The server does not expose a versioned `/v1` API prefix.

## Base URL, local development and CORS

Configure an environment-specific origin and keep route prefixes in each API call:

```ts
const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL ?? "https://localhost:7163";

export async function apiFetch(path: string, init: RequestInit = {}) {
  return fetch(`${API_BASE_URL}${path}`, init);
}
```

The checked-in backend launch profile uses `http://localhost:5137` and `https://localhost:7163` (the HTTPS profile also listens on HTTP port 5137). This repository does not configure a frontend dev server. The only configured CORS origin is `http://localhost:3000`; any other frontend origin requires server configuration. It allows any request header and method for that one origin. HTTPS redirection is enabled.

Most feature routes include `/api`; auth and CV also have `/api` explicitly. Education, certifications, languages, both track routes, and health do not. Use the exact route strings in the API contract.

## Registration and login

Register with JSON:

```http
POST /api/auth/register
Content-Type: application/json

{"fullName":"Alex Example","email":"alex@example.test","password":"ChangeMe!123","country":"Egypt"}
```

Registration returns `200` with user ID, normalized email, full name, email-verification state and initial profile completion. It invokes the configured email sender with a verification link. The current DI registration uses `LoggingEmailSender`, so source does not establish real email delivery; deployers must configure a delivery sender. The frontend receives no JWT until login. Login does not require the email to be verified.

```http
POST /api/auth/login
Content-Type: application/json

{"email":"alex@example.test","password":"ChangeMe!123"}
```

Successful login returns:

```json
{
  "token":"<access-jwt>",
  "expiresAt":"2026-12-03T13:00:00Z",
  "refreshToken":"<opaque-refresh-token>",
  "refreshTokenExpiresAt":"2026-12-10T12:00:00Z"
}
```

Attach the access token to protected calls:

```http
Authorization: Bearer <access-jwt>
```

The backend issues a JWT with user ID, email and role claims. Its configured lifetime is controlled by `Jwt:ExpiryMinutes`; inspect deployment configuration rather than hardcoding a duration. Do not put either token in URLs or logs. Client-side storage policy is not specified by backend code.

## Email verification and password reset

* Verify: `POST /api/auth/verify-email` with `{"token":"<email-token>"}`. A successful response is `{"message":"Email verified."}`. The verification token expires after 24 hours and is single-use.
* Resend: `POST /api/auth/resend-verification` with `{"email":"alex@example.test"}`. It always returns a generic success message to avoid disclosing whether the account exists.
* Start reset: `POST /api/auth/forgot-password` with `{"email":"alex@example.test"}`. It also returns a generic success response. Reset token expires after one hour.
* Complete reset: `POST /api/auth/reset-password` with `{"token":"<reset-token>","newPassword":"NewPassword!456"}`. Success revokes the user's active refresh tokens. User must log in again.

## Refresh, logout and expired sessions

Refresh tokens rotate. Send the current refresh token in JSON; refresh does not require the access-token header:

```http
POST /api/auth/refresh
Content-Type: application/json

{"refreshToken":"<current-refresh-token>"}
```

On `200`, replace both the access token and refresh token with the returned values. The previous refresh token is revoked. If a revoked token is reused, the server revokes the remaining active refresh tokens in that user's token family and responds `401`.

Logout **does** require a valid access token and accepts the refresh token in the body:

```http
POST /api/auth/logout
Authorization: Bearer <access-jwt>
Content-Type: application/json

{"refreshToken":"<current-refresh-token>"}
```

Success is `200 {"message":"Logged out."}`. Only a matching, unrevoked refresh token owned by the authenticated caller is revoked. Missing, unknown, or another user's token receives the same success response, so logout does not reveal whether a supplied token exists. The frontend should send only its own current token and clear local auth state on success.

On `401` from a protected API call, attempt one refresh if a refresh token is available. If refresh fails, has expired, or has been revoked, clear local credentials and require login. Avoid refresh loops or retrying non-idempotent requests automatically: the API provides no idempotency-key mechanism.

## Validation error handling

`FieldErrors` returns a validation-problem response with an `errors` object. Map keys to form fields and preserve multiple messages:

```ts
type ValidationProblem = {
  title?: string;
  status?: number;
  errors?: Record<string, string[]>;
};

function applyProblemToForm(problem: ValidationProblem) {
  for (const [field, messages] of Object.entries(problem.errors ?? {})) {
    // Framework keys include nested paths such as skills[0].skillId.
    setFieldError(field, messages.join(" "));
  }
}
```

Keep the exact current JSON names: for example `jobTitle`, `companyOrClient`, `projectName`, `experienceLevel`, `matchScoreMin`, `matchScoreMax`. Validation enum names are case-sensitive, except the track route's special accepted value `Mid-Level`. Do not assume all `400` replies are validation problems: several CV errors are `ProblemDetails` with a `title`.

## Multipart CV upload

Use the exact field key `file`; let `fetch` set the multipart content type and boundary:

```ts
const form = new FormData();
form.append("file", file);

const response = await apiFetch("/api/cv/", {
  method: "POST",
  headers: { Authorization: `Bearer ${accessToken}` },
  body: form
});
```

Maximum accepted size is 5 MiB. Allowed extensions are `.pdf` and `.docx`, case-insensitive, and server validates signatures. It derives stored `ContentType` from extension. A new CV upload replaces the previous CV record/file and starts a new `Pending` analysis record.

## Pagination, sorting and filtering

Paginated response shape:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 0,
  "totalPages": 0,
  "hasNextPage": false,
  "hasPreviousPage": false
}
```

Example:

```ts
const response = await apiFetch(
  "/api/opportunities/?page=1&pageSize=20&sort=newest&matchScoreMin=70",
  { headers: { Authorization: `Bearer ${accessToken}` } }
);
```

Default page size is 20 and maximum is 100; assistant message history defaults to 50. The standalone Experience list at `/api/profile/me/experiences/` is paginated; the profile response's embedded `experiences` array remains unpaginated. Opportunity filters and sort values, application filters/sorts, and fixed server ordering are listed in the contract. Do not send query parameters to endpoints that do not declare them. Public catalogs and some aggregate/profile arrays remain unpaginated.

## AI operations and data statuses

Proposal generation and assistant message sending may make an external provider request. Show a loading state and allow for provider-configured timeouts (default 30 seconds; configuration range 1–300 seconds), but there is no guaranteed response-time SLA. Do not automatically retry a mutation without user intent.

Provider error map:

| Status | `providerStatus` values | Frontend action |
|---|---|---|
| `429` | `RateLimited`, `TokenOrUsageLimit` | Back off; retry only with an explicit bounded policy and no rapid loop. |
| `502` | `InvalidResponse`, `ProviderRejectedRequest` | Show a recoverable generation failure; user may retry. |
| `503` | `NotConfigured`, `ProviderUnavailable` | Provider is unavailable/not configured; retry later. |
| `504` | `ProviderTimeout` | Request timed out; retry later or let user retry. |

AI problem body includes `title`, `status`, `detail` and `providerStatus`. Proposal generation returns status values such as `AwaitingAnswers`, `AwaitingApproval`, `Completed`; it can return questions and no proposals until answers/approval are submitted. Proposal styles are `ShortDirect`, `CreativePersuasive`, `DetailedProfessional`.

Opportunity intelligence score/factor/client routes return deterministic scoring with an `aiStatus`; provider failure does not necessarily change the HTTP success status. Inspect `isComplete`, `coveragePercentage`, each factor's `isAvailable` and `missingFactors`. A missing factor has a null score; do not interpret a missing score as zero or as probability of winning. Scoring factor weights are `40,40,10,6,4` for skill/experience, client hiring, budget fairness, reliability, and clarity.

Opportunity `sourceType` values are `Live`, `Synced`, `Manual`, `Demo`; `dataStatus` values are `Available`, `Stale`, `MissingData`, `PendingValidation`. Platform integration status is descriptive data; there is no live connect/sync route in this backend.

## Actual enum values

Use exact case-sensitive values as listed here; the track-level route alone translates `Mid` to `Mid-Level`.

* Experience level: `Junior`, `Mid`, `Senior`, `Expert`; Track API: `Junior`, `Mid-Level`, `Senior`, `Expert`.
* Skill level: `Beginner`, `Intermediate`, `Advanced`, `Expert`.
* Availability: `FullTime`, `PartTime`, `Weekends`, `NotAvailable`.
* Work type: `Any`, `Remote`, `Onsite`, `Hybrid`.
* Preferred budget type: `Any`, `Fixed`, `Hourly`; opportunity budget type: `Fixed`, `Hourly`.
* Language proficiency: `Basic`, `Conversational`, `Fluent`, `Native`.
* Preferences: language `English`, `Arabic`; theme `Light`, `Dark`, `System`.
* Application status: `UnderReview`, `Accepted`, `Rejected`; source type `SubmittedThroughFreelanceRadar`, `ExternalManualEntry`, `AuthorizedPlatformIntegration`; status source `Manual`, `AuthorizedPlatformSync`.
* CV analysis: `Pending`, `Processing`, `Completed`, `Failed`, `Confirmed`, `Discarded`.
* Platform integration: `OfficialIntegrationAvailable`, `AuthorizationRequired`, `LimitedAccess`, `ManualOnly`, `DemoOnly`, `Unsupported`; connection method `OfficialApiOauth`, `AuthorizedIntegration`, `ManualPlatformLink`; connection status `NotConnected`, `Connecting`, `UnderReview`, `Connected`, `LimitedAccess`, `ConnectionExpired`, `ConnectionError`.
* Proposal style: `ShortDirect`, `CreativePersuasive`, `DetailedProfessional`; proposal status `Draft`, `Saved`, `Superseded`; generation status `AwaitingAnswers`, `AwaitingApproval`, `Completed`, `Failed`.
* Assistant role: `User`, `Assistant`.
* Priority label: `LowPriority`, `ConsiderPriority`, `StrongPriority`, `ExcellentPriority`; eligibility `Eligible`, `Ineligible`, `Unknown`; application limit `NotVerified`, `Available`, `LimitReached`, `Unknown`.

## CORS and rate limits

CORS allows origin `http://localhost:3000`, any header and any method. No endpoint rate-limiting middleware or per-user HTTP rate limit is configured in `Program.cs`. `AiProvider:MaxRequestsPerMinute` has a default value of 20, but the code does not consume it to enforce a limit; do not treat it as a frontend quota. Provider settings also contain timeout/input/output/token/retry controls. There is no API-level `Retry-After` contract documented by the endpoint handlers.

## Unsupported frontend operations

Do not implement API calls for notification inbox/unread/mark-read, proposal performance feedback/learning, change email, authenticated change password, profile-photo upload, delete account, or platform connect/disconnect/OAuth/sync. These routes are absent. CV extraction is not yet a real AI extraction operation: analysis start currently produces an empty completed draft; do not promise extracted content before the user edits/confirms it.

## Open integration details

Backend code does not define frontend token storage policy, retry/backoff schedule, AI latency SLA, or notification delivery behavior. The Development OpenAPI document includes the HTTP Bearer JWT scheme and applies it to protected operations. Some request/response details remain endpoint-specific, so inspect `/openapi/v1.json` in Development alongside this contract rather than relying on it as the sole source of frontend types.
