# FreelanceRadar

> **Your AI-powered freelancing assistant.**

FreelanceRadar is a mobile-first product that helps freelancers find the right projects, decide which ones are worth applying to, write better proposals, and keep track of every application in one place. This repository contains the **backend API**, built with ASP.NET Core Minimal APIs and SQL Server. It is a college team project.

![Platform](https://img.shields.io/badge/platform-ASP.NET%20Core-512BD4)
![Database](https://img.shields.io/badge/database-SQL%20Server-CC2927)
![Docs](https://img.shields.io/badge/API%20docs-Scalar%20%2B%20Swagger-blue)

---

## Table of contents

1. [Product vision](#1-product-vision)
2. [Feature status](#2-feature-status)
3. [Architecture](#3-architecture)
4. [Tech stack](#4-tech-stack)
5. [Database design](#5-database-design)
6. [Authentication and security](#6-authentication-and-security)
7. [API overview](#7-api-overview)
8. [Validation rules](#8-validation-rules)
9. [AI design](#9-ai-design)
10. [Freelance platform integration policy](#10-freelance-platform-integration-policy)
11. [Getting started](#11-getting-started)
12. [Configuration reference](#12-configuration-reference)
13. [CORS and frontend integration](#13-cors-and-frontend-integration)
14. [Project structure](#14-project-structure)
15. [Testing](#15-testing)
16. [Troubleshooting](#16-troubleshooting)
17. [Known limitations](#17-known-limitations)
18. [Team](#18-team)

---

## 1. Product vision

Freelancers lose time scrolling through several marketplaces, guessing which projects are worth their effort, and rewriting similar proposals. FreelanceRadar solves that in one place.

The product covers this user journey:

1. Create an account and sign in.
2. Build a professional profile: personal info, professional tracks, skills, education, certifications, languages, work experience, and portfolio projects.
3. Upload a CV and review the analysis.
4. Browse platforms and opportunities in one unified model.
5. See a match score and an AI opportunity score for each opportunity, with client intelligence and prioritization.
6. Generate proposals with the AI proposal generator, then review and edit versions.
7. Ask the AI assistant for advice, proposal improvements, or opportunity evaluation.
8. Save opportunities and track every application, whether it was sent through FreelanceRadar or directly on a platform.
9. See everything on a dashboard.

---

## 2. Feature status

| Area | Feature | Status |
| --- | --- | --- |
| Auth | Register, login, refresh token, logout, email verification, password reset | Implemented |
| Users | Current user, admin user list | Implemented |
| Catalog | Categories, skills, skills catalog, professional tracks | Implemented |
| Profile | Basic profile, categories, skills with levels | Implemented |
| Profile | Experiences, portfolios, education, certifications, languages, tracks | Implemented |
| Profile | Server-side profile completion score | Implemented |
| CV | Upload, get, download, delete | Implemented |
| CV | Analysis review (draft, edit, confirm, discard) | In progress: analysis starts as an empty draft, no real extraction yet |
| Platforms | Platform directory and the user's connections (read-only) | Implemented |
| Opportunities | Search, filters, sorting, pagination, recommended, new, stats, detail | Implemented |
| Saved | Save, list, status, remove | Implemented |
| Applications | Tracker, manual applications, stats, status and notes | Implemented |
| Preferences | Get and update, with defaults | Implemented |
| Matching | Match analysis and refresh | Implemented |
| AI | Opportunity intelligence, prioritization | Implemented |
| AI | Proposal generator with versions, AI assistant | Implemented |
| Dashboard | Summary endpoint | Implemented |
| Quality | Automated integration tests | Implemented |
| Engagement | Notifications | Not built |
| Settings | Account settings (change email, change password, photo, delete account) | Not built |
| Platforms | Connect, disconnect, sync | Not built |
| AI | Proposal performance learning | Not built |

---

## 3. Architecture

The backend uses ASP.NET Core **Minimal APIs**. Endpoints are grouped by feature and mapped through extension methods.

```mermaid
flowchart LR
    Client[Frontend client] -->|HTTP + JSON| MW[Middleware: exception handling, CORS, authentication, authorization]
    MW --> EP[Endpoint groups]
    EP --> VAL[Validation helpers]
    EP --> SVC[Services]
    EP --> DB[(AppDbContext / EF Core)]
    SVC --> DB
    SVC --> AI[AI provider: Gemini]
    DB --> SQL[(SQL Server)]
```

| Layer | Folder | Responsibility |
| --- | --- | --- |
| Endpoints | `Endpoints` | Route groups, request and response records, HTTP results |
| Data | `Data` | `AppDbContext`, EF Core configuration, migrations, seed data |
| Models | `Models` | Database entities |
| Services | `Services` | Business services: tokens, email sender, profile completion, matching, AI |
| Helpers | `Helpers` | Shared helpers such as `FieldErrors` and the current user helper |

### Design decisions

- **Minimal APIs with grouped routes.** Each feature maps its own group, which keeps `Program.cs` small.
- **Entities are never returned directly.** Endpoints return dedicated response records, so `PasswordHash` is never exposed.
- **Ownership by token.** All `me` endpoints use the user id from the JWT. A resource owned by someone else returns 404, the same as a missing one.
- **Server-owned business rules.** Profile completion and matching are calculated on the server. The frontend must not recalculate them.
- **Consistent errors.** Validation failures return `application/problem+json` with an `errors` object keyed by field name.
- **AI never blocks the core product.** Matching and prioritization are deterministic. Intelligence returns a deterministic result even when the AI provider fails.

---

## 4. Tech stack

| Technology | Purpose |
| --- | --- |
| .NET 10, ASP.NET Core Minimal APIs | HTTP API |
| Entity Framework Core | ORM and migrations |
| SQL Server | Relational database |
| JWT Bearer (HS256) with refresh tokens | Authentication |
| ASP.NET Core Identity `IPasswordHasher<User>` | Password hashing |
| Gemini | AI provider |
| OpenAPI, Swagger and Scalar | Interactive API documentation (Development only) |
| .NET user-secrets | Local secret storage |
| Integration tests on SQL Server | Automated tests |
| Docker | Containerization |

Input validation is written with the `FieldErrors` helper plus regular expressions, not with a validation library.

---

## 5. Database design

The schema is managed with EF Core migrations, and seed data fills the catalog tables. Column-level detail lives in the `Models` folder and the entity configurations in `Data`.

| Group | Entities |
| --- | --- |
| Accounts | User, EmailVerificationToken, PasswordResetToken, RefreshToken |
| Profile | FreelancerProfile, Experience, Portfolio, Education, Certification, UserLanguage |
| Catalog | Category, Skill, SkillCategory (junction), ProfessionalTrack |
| Profile links | UserCategory, UserSkill (with level and years), UserProfessionalTrack (with level) |
| CV | CvFile, CvAnalysis |
| Platforms | Platform, UserPlatformConnection |
| Opportunities | Opportunity, OpportunitySkill, Client |
| Tracking | SavedOpportunity, Application |
| Preferences | UserPreference |
| Matching | MatchResult (cached) |
| AI | Proposal, ProposalGeneration, AssistantConversation, AssistantMessage |

Notes:

- Category, skill and track ids come from seed data. Clients must load them from the API and never hard-code ids.
- Experience uses `jobTitle` and `companyOrClient` in the API, while the model keeps `Title` and `Company`.
- Years of experience are stored as decimals with one fractional digit.

---

## 6. Authentication and security

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    participant D as Database
    C->>A: POST /api/auth/register
    A->>D: Validate, hash password, save user and profile
    A-->>C: 200 user summary, verification email sent
    C->>A: POST /api/auth/login
    A->>D: Find user by lowercase email, verify hash
    A-->>C: 200 token, expiresAt, refreshToken
    C->>A: Request with Authorization Bearer token
    A-->>C: Protected resource
    C->>A: POST /api/auth/refresh
    A-->>C: New token pair, old refresh token revoked
```

| Topic | Behavior |
| --- | --- |
| Registration | Creates a user and a profile with `fullName` and `country`. It does not log the user in and it sends a verification email. |
| Passwords | Hashed with ASP.NET Core Identity. Never stored or returned in plain text. |
| Password rules | 8 to 128 characters with lowercase, uppercase, digit, and a special character. Rejected if it contains the part of the email before the `@`. |
| Login | Returns `401` for an unknown email or a wrong password, and `403` for an inactive account. Unverified email does not block login. |
| JWT | HS256, access token lifetime set by `Jwt:ExpiryMinutes`. |
| Refresh tokens | Rotate on every refresh. Reusing a revoked token revokes the user's remaining active tokens. |
| Logout | Requires a valid access token and revokes the matching refresh token. |
| Password reset | Reset revokes all active refresh tokens for the user. |
| Roles | `User` and `Admin`. Only `GET /api/users/` requires `Admin`. |
| Secrets | `Jwt:Key` and `EncryptionSettings:Key` are kept in user-secrets. `appsettings.json` contains no real secrets. |

---

## 7. API overview

This is a summary. The full request and response details, DTOs, enums and examples are in [docs/FRONTEND_API_CONTRACT.md](docs/FRONTEND_API_CONTRACT.md).

Most routes live under `/api`. Profile credentials (education, certifications, languages) and tracks are mapped without the `/api` prefix, and the contract lists the exact path of each one.

| Area | Main endpoints |
| --- | --- |
| Auth | `POST /api/auth/register`, `/login`, `/verify-email`, `/resend-verification`, `/forgot-password`, `/reset-password`, `/refresh`, `/logout` |
| Users | `GET /api/users/me`, `GET /api/users/` (Admin) |
| Catalog | `GET /api/categories`, `/api/skills`, `/api/skills/catalog`, `/tracks/` |
| Profile | `GET/PUT /api/profile/me/`, `PUT /api/profile/me/categories`, `PUT /api/profile/me/skills` |
| Profile sections | Experiences, portfolios, education, certifications, languages and tracks, each with list, create, update and delete |
| CV | `POST/GET/DELETE /api/cv/`, `GET /api/cv/file`, and the analysis routes under `/api/cv/analysis` |
| Platforms | `GET /api/platforms/`, `GET /api/profile/me/platform-connections/` |
| Opportunities | `GET /api/opportunities/`, `/recommended`, `/new`, `/stats`, `/{id}`, `/{id}/skills`, `/{id}/source`, `/prioritized`, `/{id}/priority` |
| Saved | `GET/POST /api/saved-opportunities/`, `GET /{opportunityId}/status`, `DELETE /{opportunityId}` |
| Applications | `GET/POST /api/applications/`, `POST /manual`, `GET /stats`, `GET /{id}`, `PUT /{id}/status`, `PUT /{id}/notes`, `DELETE /{id}` |
| Preferences | `GET/PUT /api/preferences/` |
| Matching | `GET /api/matching/`, `POST /api/matching/refresh`, `GET /api/matching/{opportunityId}` |
| Intelligence | `GET /api/intelligence/opportunities/{opportunityId}/score`, `/factors`, `/client` |
| Proposals | `POST /api/proposals/generate`, `GET /{proposalId}`, `GET /{proposalId}/versions`, `PUT /{proposalId}`, `POST /{proposalId}/regenerate`, `POST /{proposalId}/save` |
| Assistant | Conversations and messages under `/api/assistant/conversations` |
| Dashboard | `GET /api/dashboard/` |
| Health | `GET /health` |

Conventions:

- JSON uses camelCase property names, and dates are ISO-8601 strings.
- Lists are paged with `page` and `pageSize` (default 20, maximum 100). The response shape is `items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasNextPage`, `hasPreviousPage`.
- Protected endpoints need `Authorization: Bearer <token>`.
- Create endpoints return `201` with a `Location` header. Delete endpoints return `204`.

### Error format

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "email": ["Email is required."] },
  "traceId": "00-..."
}
```

Some `401` responses from the authentication middleware have no body.

---

## 8. Validation rules

| Endpoint | Field | Rule |
| --- | --- | --- |
| Register | fullName | Required, 2 to 100 characters |
| Register | email | Required, valid format, maximum 254 characters, part before `@` maximum 64, stored lowercase |
| Register | password | 8 to 128 characters, lowercase, uppercase, digit and special character, must not contain the email name part |
| Register | country | Optional, maximum 100 characters |
| Profile | fullName | Required, 1 to 100 characters |
| Profile | headline, bio | Maximum 150 and 2000 |
| Profile | yearsOfExperience | 0 to 60, one decimal place |
| Profile | preferredBudgetMin, preferredBudgetMax | Not negative, two decimals |
| Profile | preferredCurrency | Three uppercase letters, required when a budget is sent |
| Profile | linkedInUrl, gitHubUrl, portfolioWebsiteUrl | Absolute HTTP or HTTPS URL, maximum 500 |
| Categories | categoryIds | Maximum 20, unique, must exist |
| Skills | skills | Maximum 100, unique, known and active, years 0 to 60 |
| Experience | jobTitle | Required, maximum 150 |
| Experience | startDate, endDate | `yyyy-MM-dd`, `endDate` not before `startDate` |
| Portfolio | projectName | Required, maximum 150 |
| Portfolio | projectUrl, imageUrl | Absolute HTTP or HTTPS URL, maximum 500 |
| Education | institution, degree | Required, maximum 200 and 150 |
| Certifications | certificateName | Required, maximum 200 |
| Languages | language, proficiencyLevel | Required, language maximum 50, proficiency from the enum |
| Tracks | experienceLevel | `Junior`, `Mid-Level`, `Senior` or `Expert` |
| CV upload | file | `.pdf` or `.docx`, maximum 5 MiB, extension and file signature must match |
| Proposals | content | Required, maximum 10000 |
| Assistant | content | Required, maximum 4000 |

Per-user limits: 50 experiences, 50 portfolios, 30 education entries, 50 certifications and 20 languages.

---

## 9. AI design

The AI features run through a provider layer with a Gemini adapter.

| Feature | How it works |
| --- | --- |
| Professional context | Builds a summary of the user's profile for the AI prompts |
| Matching | Deterministic. Compares the profile with the opportunity and caches the result |
| Opportunity intelligence | Score from 0 to 100 with factors, coverage and a summary. A provider failure is reported in `aiStatus` and the deterministic summary remains |
| Prioritization | Deterministic ranking of opportunities, with an explanation for each one |
| Proposal generator | Generates proposals, can ask clarifying questions first, and keeps every version. Required skills are included in the prompt |
| AI assistant | Conversations with stored messages, optionally tied to an opportunity or a proposal |

### AI failure handling

| Provider failure | HTTP status |
| --- | --- |
| Timeout | 504 |
| Rate limited, or token or usage limit | 429 |
| Not configured, or provider unavailable | 503 |
| Invalid response, or request rejected | 502 |

These responses use `application/problem+json` with the title `AI provider request failed.` and a `providerStatus` extension.

---

## 10. Freelance platform integration policy

Platforms in the catalog: Freelancer.com, Upwork, Mostaql, Nafezly, Khamsat.

- No fake integrations. Connection status reflects reality.
- Marketplace passwords are never stored.
- A manual profile link does not grant access to private account data.
- Data is labelled by source. Demo data is never presented as live.
- Real-time monitoring is not promised where a platform does not support it.
- Today the platform endpoints are read-only. Connect, disconnect and sync are not built.

---

## 11. Getting started

### Prerequisites

- .NET 10 SDK
- A SQL Server instance
- Git

### Run locally

```powershell
git clone https://github.com/AnsElgyarDev/FreelanceRadar.git
cd FreelanceRadar/src/FreelanceRadar
dotnet user-secrets set "Jwt:Key" "<your-long-random-secret>"
dotnet user-secrets set "EncryptionSettings:Key" "<your-encryption-key>"
dotnet run
```

The API runs locally at `http://localhost:5137`. In the Development environment the interactive docs are available at `/scalar/v1` and the OpenAPI document at `/openapi/v1.json`.

### Try it in Scalar

1. Call `POST /api/auth/register`, then `POST /api/auth/login`.
2. Copy the `token` from the login response.
3. Authorize in Scalar with the Bearer token.
4. Call `GET /api/users/me` to verify, then `GET /api/profile/me/`.

---

## 12. Configuration reference

| Setting | Meaning | Where |
| --- | --- | --- |
| `Jwt:Key` | HS256 signing key | user-secrets |
| `Jwt:ExpiryMinutes` | Access token lifetime | appsettings.json |
| `EncryptionSettings:Key` | Encryption key | user-secrets |
| Database connection string | SQL Server connection | appsettings.json or user-secrets |
| AI provider settings | Gemini configuration and request timeout | appsettings.json and user-secrets |

Never commit real secrets. Keep them in user-secrets for development.

---

## 13. CORS and frontend integration

- Program.cs allows the origins `http://localhost:3000` and `http://localhost:5173`.
- Start with [docs/FRONTEND_API_CONTRACT.md](docs/FRONTEND_API_CONTRACT.md), then [docs/FRONTEND_INTEGRATION_GUIDE.md](docs/FRONTEND_INTEGRATION_GUIDE.md).
- On a `401` response, refresh the token with `POST /api/auth/refresh`, and send the user to login if that fails.
- Use the `errors` object of a `400` response to show messages next to the matching form fields.
- Load category, skill and track ids from the API.
- Do not add `/api` to the root-mapped profile credential and track routes, and do not omit it from the others.

---

## 14. Project structure

```text
FreelanceRadar/
├── docs/
│   ├── Design.md
│   ├── Spec.md
│   ├── P1-Plan.md
│   ├── P2-Plan.md
│   ├── FRONTEND_API_CONTRACT.md
│   └── FRONTEND_INTEGRATION_GUIDE.md
├── reports/
├── src/
│   └── FreelanceRadar/
│       ├── Data/
│       ├── Endpoints/
│       ├── Helpers/
│       ├── Models/
│       ├── Services/
│       └── Program.cs
├── tests/
│   └── FreelanceRadar.Tests/
├── Dockerfile
└── FreelanceRadar.slnx
```

The `reports` folder holds one implementation report per feature.

---

## 15. Testing

The test project runs integration tests against SQL Server and covers authentication, profile, catalog, skills, experiences, portfolios, opportunities, saved opportunities, applications, preferences, matching, dashboard, intelligence, prioritization, proposals and the assistant.

```powershell
dotnet test
```

The suite has 552 tests.

---

## 16. Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| 400 with an `errors` object | Validation failed | Read each message under its field key |
| 400 with `detail` | Malformed JSON, wrong type, or bad date format | Check the body and use `yyyy-MM-dd` for dates |
| 401 on login | Wrong email or password | Use the same password you registered with |
| 401 on a protected call | Missing, invalid, or expired token | Refresh the token or log in again |
| 403 on login | The account is inactive | Contact an admin |
| 403 on `/api/users/` | The user is not Admin | Use an Admin account |
| 404 on a resource | It does not exist or belongs to another user | Check the id |
| 409 on register | Email already registered | Use another email or log in |
| 502, 503, 504 or 429 on proposals and assistant | AI provider problem | Check the `providerStatus` and the provider configuration |
| CORS error in the browser | Frontend origin is not allowed | Add the origin in Program.cs |
| Scalar is not available | App is not running in Development | Set the Development environment |

---

## 17. Known limitations

- Notifications, proposal performance learning, account settings and platform connect and sync are not built.
- CV analysis starts as an empty draft. Confirming it saves only the summary into the profile bio. No real text extraction runs.
- The email sender logs messages instead of sending them, so verification and reset emails are not delivered until a real sender is configured.
- Login does not require a verified email.
- There is no rate limiting.

---

## 18. Team

| Name | Role |
| --- | --- |
| Anas El-Gayar | Backend developer |

Use conventional commit messages, for example `feat(AuthEndpoints): ...` or `test(catalog): ...`.
