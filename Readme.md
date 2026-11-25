# FreelanceRadar

> **Your AI-powered freelancing assistant.**

FreelanceRadar is a mobile-first product that helps freelancers find the right projects, decide which ones are worth applying to, write better proposals, and keep track of every application in one place. This repository contains the **backend API**, built with ASP.NET Core Minimal APIs and SQL Server. It is a college team project.

![Status](https://img.shields.io/badge/status-in%20development-orange)
![Platform](https://img.shields.io/badge/platform-ASP.NET%20Core-512BD4)
![Database](https://img.shields.io/badge/database-SQL%20Server-CC2927)
![Docs](https://img.shields.io/badge/API%20docs-Scalar-blue)

---

## Table of contents

1. [Product vision](#1-product-vision)
2. [Feature status](#2-feature-status)
3. [Architecture](#3-architecture)
4. [Tech stack](#4-tech-stack)
5. [Database design](#5-database-design)
6. [Authentication and security](#6-authentication-and-security)
7. [API reference (implemented)](#7-api-reference-implemented)
8. [Validation rules](#8-validation-rules)
9. [Planned product modules](#9-planned-product-modules)
10. [AI design (planned)](#10-ai-design-planned)
11. [Freelance platform integration policy (planned)](#11-freelance-platform-integration-policy-planned)
12. [Getting started](#12-getting-started)
13. [Configuration reference](#13-configuration-reference)
14. [CORS and frontend integration](#14-cors-and-frontend-integration)
15. [Project structure](#15-project-structure)
16. [Testing](#16-testing)
17. [Troubleshooting](#17-troubleshooting)
18. [Roadmap](#18-roadmap)
19. [Team and contributing](#19-team-and-contributing)
20. [License](#20-license)

---

## 1. Product vision

Freelancers lose time scrolling through several marketplaces, guessing which projects are worth their effort, and rewriting similar proposals. FreelanceRadar is designed to solve that in one place.

The target product covers this user journey:

1. Create an account and sign in.
2. Build a professional profile: personal info, professional tracks, skills, work experience, and portfolio projects.
3. Upload a CV, review the extracted data, and confirm it.
4. Connect freelance platforms (Freelancer.com, Upwork, Mostaql, Nafezly, Khamsat).
5. Open the radar dashboard and browse opportunities from all platforms in one unified model.
6. See an AI match score and an AI opportunity score (0 to 100) for each opportunity, with client and project intelligence.
7. Generate proposals in three styles with the AI proposal generator, then review and edit them.
8. Ask the AI freelance assistant for advice, proposal improvements, or opportunity evaluation.
9. Save opportunities and track every application, whether it was sent through FreelanceRadar or directly on a platform.
10. Receive notifications and manage settings.

> **Important:** the backend is being built in phases. Section 2 states exactly what works today and what is only planned. Nothing in the planned list should be treated as available.

---

## 2. Feature status

| Area          | Feature                                                                        | Status                                   |
| ------------- | ------------------------------------------------------------------------------ | ---------------------------------------- |
| Auth          | Register, login (JWT)                                                          | Implemented                              |
| Auth          | Refresh token, logout, email verification, password reset                      | Planned                                  |
| Users         | Current user, admin user list                                                  | Implemented                              |
| Catalog       | Categories and skills library (public)                                         | Implemented                              |
| Profile       | Basic profile, categories, skills with levels                                  | Implemented                              |
| Profile       | Work experiences (CRUD)                                                        | Implemented                              |
| Profile       | Portfolio projects (CRUD)                                                      | Implemented                              |
| Profile       | Server-side profile completion score                                           | Implemented                              |
| Profile       | Professional tracks with per-track level, education, certifications, languages | Planned                                  |
| Profile       | CV upload and analysis                                                         | Planned                                  |
| Platforms     | Platform metadata and per-user connections                                     | Planned                                  |
| Opportunities | Unified opportunity model, search, filters, pagination                         | Planned                                  |
| AI            | Opportunity matching and AI opportunity score                                  | Planned                                  |
| AI            | Proposal generator and AI assistant                                            | Planned                                  |
| Tracking      | Saved opportunities and unified application tracker                            | Planned                                  |
| Engagement    | Notifications and user settings                                                | Planned                                  |
| Dashboard     | Radar dashboard API and career intelligence                                    | Planned                                  |
| Quality       | Automated tests project                                                        | Implemented (see [Testing](#16-testing)) |

---

## 3. Architecture

The backend uses ASP.NET Core **Minimal APIs**. Endpoints are grouped by feature and mapped through extension methods, for example `MapAuthEndpoints`.

```mermaid
flowchart LR
    Client[Frontend client] -->|HTTPS + JSON| MW[Middleware: exception handling, CORS, authentication, authorization]
    MW --> EP[Endpoint groups]
    EP --> VAL[Validation helpers]
    EP --> SVC[Services]
    EP --> DB[(AppDbContext / EF Core)]
    SVC --> DB
    DB --> SQL[(SQL Server)]
```

| Layer     | Folder      | Responsibility                                                 |
| --------- | ----------- | -------------------------------------------------------------- |
| Endpoints | `Endpoints` | Route groups, request and response records, HTTP results       |
| Data      | `Data`      | `AppDbContext`, EF Core configuration, migrations, seed data   |
| Models    | `Models`    | Database entities (User, FreelancerProfile, Skill, and others) |
| Services  | `Services`  | Business services such as token creation (`ITokenService`)     |
| Helpers   | `Helpers`   | Shared helpers such as `FieldErrors` and `ProfileCompletion`   |

### Design decisions

- **Minimal APIs with grouped routes.** Each feature maps its own group under `/api`, which keeps `Program.cs` small.
- **Entities are never returned directly.** Endpoints return anonymous or dedicated response objects, so `PasswordHash` is never exposed.
- **Ownership by token.** All `me` endpoints use the user id from the JWT. A resource owned by someone else returns 404, the same as a missing one.
- **Server-owned business rules.** Profile completion is calculated on the server. The frontend must not recalculate it.
- **Consistent errors.** Validation failures return `application/problem+json` with an `errors` object keyed by field name.

---

## 4. Tech stack

| Technology                                    | Purpose                       | Where used                                                         |
| --------------------------------------------- | ----------------------------- | ------------------------------------------------------------------ |
| ASP.NET Core Minimal APIs                     | HTTP API                      | `Endpoints`, `Program.cs`                                          |
| Entity Framework Core                         | ORM and migrations            | `Data`, all endpoints                                              |
| SQL Server                                    | Relational database           | `Microsoft.Data.SqlClient`, unique-constraint handling on register |
| JWT Bearer (HS256)                            | Authentication                | `ITokenService`, authorization middleware                          |
| ASP.NET Core Identity `IPasswordHasher<User>` | Password hashing              | Register and login                                                 |
| OpenAPI and Scalar                            | Interactive API documentation | Development only                                                   |
| .NET user-secrets                             | Local secret storage          | Development configuration                                          |
| Docker                                        | Containerization              | `Dockerfile` at the repository root                                |

TODO: .NET target version, exact package list and versions (from the `.csproj` files).
TODO: purpose of `EncryptionSettings:Key` (the app requires it, but its use is not documented yet).

Input validation is currently written manually with the `FieldErrors` helper plus regular expressions, not with a validation library.

---

## 5. Database design

### Implemented schema

```mermaid
erDiagram
    Users ||--o| FreelancerProfiles : has
    Users ||--o{ Experiences : has
    Users ||--o{ Portfolios : has
    Users ||--o{ RefreshTokens : has
    Users ||--o{ UserCategories : selects
    Users ||--o{ UserSkills : has
    Categories ||--o{ UserCategories : chosen_in
    Categories ||--o{ SkillCategory : groups
    Skills ||--o{ SkillCategory : belongs_to
    Skills ||--o{ UserSkills : used_in
    RefreshTokens ||--o| RefreshTokens : replaced_by
```

| Table              | Purpose                                           | Key columns                                                                                                                                                      |
| ------------------ | ------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Users              | Account, credentials, role                        | Id (GUID), Email (unique, lowercase), PasswordHash, Role, IsActive, LastLoginAt, CreatedAt                                                                       |
| FreelancerProfiles | One profile per user                              | Id, UserId, FullName, Headline, Bio, Country, YearsOfExperience, ExperienceLevel, PreferredBudgetMin, PreferredBudgetMax, PreferredCurrency, PreferredBudgetType |
| Experiences        | Work history                                      | Id, UserId, Title, Company, StartDate, EndDate, Description                                                                                                      |
| Portfolios         | Portfolio projects                                | Id, UserId, Title, Description, ProjectUrl, ImageUrl, CompletedAt                                                                                                |
| Categories         | Skill and work categories                         | Id, Name, Slug                                                                                                                                                   |
| Skills             | Skills library (only active skills are exposed)   | Id, Name, NormalizedName, IsActive                                                                                                                               |
| SkillCategory      | Many-to-many between skills and categories        | SkillId, CategoryId                                                                                                                                              |
| UserCategories     | Categories a user selects                         | UserId, CategoryId                                                                                                                                               |
| UserSkills         | Skills a user has, with level                     | UserId, SkillId, Level, YearsOfExperience                                                                                                                        |
| RefreshTokens      | Token storage structure (no endpoint uses it yet) | Id, UserId, TokenHash, ExpiresAt, CreatedAt, CreatedByIp                                                                                                         |

Notes:

- Category and skill ids come from database seed data. Clients must load them from the API and never hard-code ids.
- The `RefreshTokens` table exists in the model, but no refresh or logout endpoint exists yet.
- TODO: confirm the full column lists of `FreelancerProfiles`, `Experiences`, `Portfolios` and `RefreshTokens` from the entity classes.

### Planned entities

Opportunities, Clients, PlatformConnections, SavedOpportunities, Proposals, Applications, Notifications, AssistantConversations, AssistantMessages, UserPreferences, and professional tracks, education, certifications, and languages. See [Planned product modules](#9-planned-product-modules).

---

## 6. Authentication and security

### Flow

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    participant D as Database
    C->>A: POST /api/auth/register
    A->>D: Validate, hash password, save user and profile
    A-->>C: 200 user summary
    C->>A: POST /api/auth/login
    A->>D: Find user by lowercase email, verify hash
    A-->>C: 200 token and expiresAt
    C->>A: Request with Authorization Bearer token
    A-->>C: Protected resource
```

| Topic          | Behavior                                                                                                                                     |
| -------------- | -------------------------------------------------------------------------------------------------------------------------------------------- |
| Registration   | Creates a user and a profile with `fullName` and `country`. It does not log the user in.                                                     |
| Passwords      | Hashed with ASP.NET Core Identity `IPasswordHasher<User>`. Never stored or returned in plain text.                                           |
| Password rules | 8 to 128 characters with lowercase, uppercase, digit, and a special character. Rejected if it contains the part of the email before the `@`. |
| Login          | Returns the same `401` message for an unknown email and a wrong password.                                                                    |
| JWT            | HS256, lifetime 60 minutes (`Jwt:ExpiryMinutes`), zero clock skew, issuer `FreelanceRadar`, audience `FreelanceRadar.Clients`.               |
| Claims         | User id (`NameIdentifier`), email, and role (`User` or `Admin`), using long .NET claim URIs.                                                 |
| Expiry         | There is no refresh endpoint. On `401` the client sends the user back to login.                                                              |
| Roles          | `User` and `Admin`. Only `GET /api/users/` requires `Admin`.                                                                                 |
| Secrets        | `Jwt:Key` and `EncryptionSettings:Key` are kept in user-secrets. `appsettings.json` contains no real secrets.                                |

Known gaps: login does not check `isActive` or `isEmailVerified`, and there is no rate limiting, password reset, or email verification endpoint yet.

---

## 7. API reference (implemented)

### Conventions

| Item             | Value                                                             |
| ---------------- | ----------------------------------------------------------------- |
| Base URL (http)  | `http://localhost:5137`                                           |
| Base URL (https) | `https://localhost:7163`                                          |
| Route prefix     | `/api`                                                            |
| Format           | JSON, `camelCase` property names                                  |
| Auth header      | `Authorization: Bearer <token>`                                   |
| Enums            | Sent and received as case-sensitive strings                       |
| Dates            | `yyyy-MM-dd` for dates, UTC ISO 8601 ending in `Z` for timestamps |
| Ids              | User id is a GUID. All other ids are integers.                    |
| Nulls            | Optional fields come back as `null` and are never omitted         |
| Text input       | Trimmed. Empty or whitespace-only means not provided.             |

### Endpoint summary

| Method | Path                               | Auth  | Success                   |
| ------ | ---------------------------------- | ----- | ------------------------- |
| POST   | `/api/auth/register`               | None  | 200                       |
| POST   | `/api/auth/login`                  | None  | 200                       |
| GET    | `/api/categories`                  | None  | 200                       |
| GET    | `/api/skills`                      | None  | 200                       |
| GET    | `/api/skills/catalog`              | None  | 200                       |
| GET    | `/api/users/me`                    | User  | 200                       |
| GET    | `/api/users/`                      | Admin | 200                       |
| GET    | `/api/profile/me`                  | User  | 200                       |
| PUT    | `/api/profile/me`                  | User  | 201 first time, 200 after |
| PUT    | `/api/profile/me/categories`       | User  | 200                       |
| PUT    | `/api/profile/me/skills`           | User  | 200                       |
| GET    | `/api/profile/me/experiences`      | User  | 200                       |
| POST   | `/api/profile/me/experiences`      | User  | 201                       |
| PUT    | `/api/profile/me/experiences/{id}` | User  | 200                       |
| DELETE | `/api/profile/me/experiences/{id}` | User  | 204                       |
| GET    | `/api/profile/me/portfolios`       | User  | 200                       |
| POST   | `/api/profile/me/portfolios`       | User  | 201                       |
| PUT    | `/api/profile/me/portfolios/{id}`  | User  | 200                       |
| DELETE | `/api/profile/me/portfolios/{id}`  | User  | 204                       |

### Error format

Validation errors (400):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "fullName": ["fullName is required."],
    "skills[1].skillId": ["skillId is required."]
  }
}
```

Other problems (401 on login, 404, 409) use `application/problem+json` with a `title`:

```json
{ "type": "...", "title": "Email is already registered.", "status": 409 }
```

| Case                                               | Status | Body                                               |
| -------------------------------------------------- | ------ | -------------------------------------------------- |
| Malformed JSON, wrong type, bad date, missing body | 400    | `title`, `status`, `detail`, `instance`, `traceId` |
| Unexpected server error                            | 500    | `title`, `status`, `detail`, `instance`, `traceId` |
| Missing, invalid or expired token                  | 401    | Usually empty body                                 |
| Valid token without the Admin role                 | 403    | Usually empty body                                 |

### Auth

**POST `/api/auth/register`**

```json
{
  "fullName": "Anas El-Gayar",
  "email": "a@example.com",
  "password": "Test@1234",
  "country": "Egypt"
}
```

Response 200:

```json
{
  "id": "3f2c0a9e-0000-0000-0000-000000000000",
  "email": "a@example.com",
  "fullName": "Anas El-Gayar",
  "isEmailVerified": false,
  "isProfileCompleted": false,
  "profileCompletionPercentage": 0
}
```

Errors: 400 (keys `fullName`, `country`, `email`, `password`), 409 `Email is already registered.`

**POST `/api/auth/login`**

```json
{ "email": "a@example.com", "password": "Test@1234" }
```

Response 200:

```json
{ "token": "<jwt>", "expiresAt": "2026-11-27T12:21:00Z" }
```

Error: 401 `Invalid email or password.`

### Catalog (public)

| Endpoint                  | Description                                                 | Response shape                                          |
| ------------------------- | ----------------------------------------------------------- | ------------------------------------------------------- |
| GET `/api/categories`     | All categories ordered by id                                | `[{ "id", "name", "slug" }]`                            |
| GET `/api/skills`         | Active skills, optional `categoryId` query, ordered by name | `[{ "id", "name", "categories": [...] }]`               |
| GET `/api/skills/catalog` | Skills grouped by category                                  | `[{ "category": {...}, "skills": [{ "id", "name" }] }]` |

### Users

| Endpoint                  | Response                       |
| ------------------------- | ------------------------------ |
| GET `/api/users/me`       | `{ "id", "email", "role" }`    |
| GET `/api/users/` (Admin) | Array of `{ id, email, role }` |

### Profile

`GET /api/profile/me` returns the profile object:

| Field                       | Type           | Notes                                                                                  |
| --------------------------- | -------------- | -------------------------------------------------------------------------------------- |
| id                          | int            | Profile id, not the user id                                                            |
| fullName                    | string         |                                                                                        |
| headline                    | string or null |                                                                                        |
| bio                         | string or null |                                                                                        |
| country                     | string or null |                                                                                        |
| yearsOfExperience           | number or null |                                                                                        |
| experienceLevel             | string or null | `Junior`, `Mid`, `Senior`, `Expert`                                                    |
| preferredBudgetMin          | number or null |                                                                                        |
| preferredBudgetMax          | number or null |                                                                                        |
| preferredCurrency           | string or null | 3 uppercase letters                                                                    |
| preferredBudgetType         | string         | `Any`, `Fixed`, `Hourly`. Default `Any`.                                               |
| categories                  | array          | Ordered by id                                                                          |
| skills                      | array          | Ordered by skill name                                                                  |
| experiences                 | array          | Newest `startDate` first                                                               |
| portfolios                  | array          | Newest `completedAt` first                                                             |
| createdAt, updatedAt        | string         | UTC ISO 8601                                                                           |
| profileCompletionPercentage | int            | 0 to 100                                                                               |
| isProfileCompleted          | bool           | True when the percentage is 80 or more                                                 |
| completionSections          | object         | `personalInfo`, `skillsOrCv`, `experience`, `portfolio`, `workPreferences` as booleans |

Profile completion is calculated on the server:

| Section         | Weight | True when                                             |
| --------------- | ------ | ----------------------------------------------------- |
| personalInfo    | 10     | fullName, headline, country and bio are all non-empty |
| skillsOrCv      | 30     | At least 1 skill                                      |
| experience      | 20     | At least 1 experience                                 |
| portfolio       | 20     | At least 1 portfolio item                             |
| workPreferences | 10     | `preferredBudgetMin` or `preferredBudgetMax` is set   |

Percentage is `earned * 100 / 90`, rounded down.

**PUT `/api/profile/me`** creates or fully replaces the basic fields. Omitted fields become `null` and `preferredBudgetType` resets to `Any`. It returns 201 the first time and 200 after.

**PUT `/api/profile/me/categories`** replaces the whole set:

```json
{ "categoryIds": [1, 3] }
```

Rules: required, maximum 20, no duplicates, every id must exist.

**PUT `/api/profile/me/skills`** replaces the whole set:

```json
{ "skills": [{ "skillId": 1, "level": "Expert", "yearsOfExperience": 5 }] }
```

Rules: maximum 100 items, no duplicates, skill must be active. Levels: `Beginner`, `Intermediate`, `Advanced`, `Expert`.

### Experiences

Base path `/api/profile/me/experiences`, maximum 50 per user.

```json
{
  "id": 1,
  "title": "Backend Developer",
  "company": "Acme",
  "startDate": "2024-01-01",
  "endDate": null,
  "description": "Built REST APIs."
}
```

`endDate: null` means the current job.

| Call           | Success                    | Errors                                |
| -------------- | -------------------------- | ------------------------------------- |
| GET `/`        | 200 list                   | 401                                   |
| POST `/`       | 201 with `Location` header | 400, 401                              |
| PUT `/{id}`    | 200                        | 400, 401, 404 `Experience not found.` |
| DELETE `/{id}` | 204                        | 401, 404 `Experience not found.`      |

### Portfolios

Base path `/api/profile/me/portfolios`, maximum 50 per user.

```json
{
  "id": 1,
  "title": "E-Commerce API",
  "description": "...",
  "projectUrl": "https://github.com/x/y",
  "imageUrl": null,
  "completedAt": "2024-06-15"
}
```

`imageUrl` is a URL only. There is no image upload endpoint.

| Call           | Success                    | Errors                                    |
| -------------- | -------------------------- | ----------------------------------------- |
| GET `/`        | 200 list                   | 401                                       |
| POST `/`       | 201 with `Location` header | 400, 401                                  |
| PUT `/{id}`    | 200                        | 400, 401, 404 `Portfolio item not found.` |
| DELETE `/{id}` | 204                        | 401, 404 `Portfolio item not found.`      |

### Current limitations

- No pagination, filtering, or search on list endpoints. Lists are returned whole.
- No file upload, password reset, email verification, or rate limiting.
- Seed ids for categories and skills must not be hard-coded.

---

## 8. Validation rules

| Endpoint   | Field                                  | Rule                                                                                                         |
| ---------- | -------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| Register   | fullName                               | Required, 2 to 100 characters                                                                                |
| Register   | email                                  | Required, valid format, maximum 254 characters, part before `@` maximum 64, stored lowercase                 |
| Register   | password                               | 8 to 128 characters, lowercase, uppercase, digit and special character, must not contain the email name part |
| Register   | country                                | Optional, maximum 100 characters                                                                             |
| Profile    | fullName                               | Required, maximum 100                                                                                        |
| Profile    | headline                               | Maximum 150                                                                                                  |
| Profile    | bio                                    | Maximum 2000                                                                                                 |
| Profile    | yearsOfExperience                      | 0 to 60, one decimal place                                                                                   |
| Profile    | preferredBudgetMin, preferredBudgetMax | Not negative, two decimals, min must not exceed max                                                          |
| Profile    | preferredCurrency                      | Required when a budget is sent, 3 letters                                                                    |
| Skills     | skillId                                | Required, greater than 0, active skill, no duplicates                                                        |
| Experience | title                                  | Required, maximum 150                                                                                        |
| Experience | startDate, endDate                     | `yyyy-MM-dd`, `endDate` on or after `startDate`                                                              |
| Portfolio  | projectUrl, imageUrl                   | Absolute `http` or `https` URL, maximum 500                                                                  |

---

## 9. Planned product modules

The following modules come from the backend requirements specification. They are **not implemented yet**.

| Module                     | Planned capabilities                                                                                                                        |
| -------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------- |
| Authentication             | Email verification, forgot and reset password, refresh token rotation, logout                                                               |
| Professional profile       | Multiple professional tracks with their own experience level, education, certifications, languages, work preferences                        |
| CV management              | Secure upload, validation, analysis workflow with statuses (Pending, Processing, Completed, Failed, NeedsReview), user review before saving |
| Platform management        | Supported platforms, per-user connection records and statuses, connect and disconnect, monitoring preferences                               |
| Opportunities              | Unified model across platforms, source and freshness labels, pagination, filters, sorting, statistics                                       |
| Matching and scoring       | Match score, AI opportunity score, smart application prioritization                                                                         |
| Proposals                  | Generation in three styles, versions, regeneration, submitted snapshots                                                                     |
| AI assistant               | Conversations, messages, opportunity and proposal context                                                                                   |
| Saved opportunities        | Save, remove, list, check                                                                                                                   |
| Application tracking       | Applications from FreelanceRadar and external platforms, manual entry, statuses, statistics                                                 |
| Notifications and settings | Notification list and preferences, theme, language, account management                                                                      |
| Radar dashboard            | Aggregated dashboard API and career intelligence                                                                                            |

Planned global API rules: versioning, consistent pagination and sorting, standard error responses, Swagger and OpenAPI documentation, and a test suite that covers each module.

---

## 10. AI design (planned)

### AI opportunity score

The score ranges from 0 to 100 and uses these weights:

| Factor                            | Weight |
| --------------------------------- | ------ |
| Skill and experience match        | 40%    |
| Client hiring rate                | 40%    |
| Budget fairness                   | 10%    |
| Client reliability and reputation | 6%     |
| Project clarity                   | 4%     |

Design rules:

- Missing data never counts as zero. The score is recalculated from the available factors, and the response reports coverage, missing factors, and whether the analysis is complete.
- The hiring rate considers sample size. A client with two projects and two hires is not treated like a client with a large history.
- A client is never labelled fraudulent without sufficient evidence.
- The score is not a probability of winning the project.
- AI priority and platform eligibility are separate concepts, and no universal application limit is assumed.

### Proposal generator

- Three distinct styles: short and direct, creative and persuasive, detailed and professional.
- Uses the opportunity data, the confirmed professional profile, relevant portfolio projects, and the user instructions.
- Never fabricates experience, skills, or projects.
- Asks about four to five short questions only when essential information is missing.
- The backend never submits a proposal automatically. The user reviews it first, and the exact submitted text is stored as a snapshot.

### AI failure handling

Provider timeouts, rate limits, invalid responses, and outages return clear error codes. The backend does not return fabricated AI answers when the provider fails.

---

## 11. Freelance platform integration policy (planned)

Planned platforms: Freelancer.com, Upwork, Mostaql, Nafezly, Khamsat.

- No fake integrations. Connection status reflects reality: Not Connected, Connecting, Under Review, Connected, Limited Access, Connection Expired, Connection Error.
- Marketplace passwords are never stored.
- Tokens are stored only when an authorized integration requires them, and they are protected.
- A manual profile link does not grant access to private account data.
- Data is labelled by source: Live, Synced, Manual, or Demo. Demo data is never presented as live.
- Real-time monitoring is not promised where a platform does not support it.

---

## 12. Getting started

### Prerequisites

- .NET SDK (TODO: exact version)
- SQL Server instance
- Git

### Run locally

```powershell
git clone https://github.com/AnsElgyarDev/FreelanceRadar.git
cd FreelanceRadar/src/FreelanceRadar
dotnet user-secrets set "Jwt:Key" "<your-long-random-secret>"
dotnet user-secrets set "EncryptionSettings:Key" "<your-encryption-key>"
dotnet run --launch-profile https
```

TODO: connection string setting name and how to apply migrations (command and migration project).

Once the app is running in Development:

| Resource     | URL                                      |
| ------------ | ---------------------------------------- |
| Scalar UI    | `https://localhost:7163/scalar/v1`       |
| OpenAPI JSON | `https://localhost:7163/openapi/v1.json` |

### Use the API in Scalar

1. Call `POST /api/auth/register`, then `POST /api/auth/login`.
2. Copy the `token` from the login response.
3. Authorize in Scalar with the Bearer token.
4. Call `GET /api/users/me` to verify, then `GET /api/profile/me`.

---

## 13. Configuration reference

| Setting                    | Meaning                      | Required | Where              |
| -------------------------- | ---------------------------- | -------- | ------------------ |
| `Jwt:Key`                  | HS256 signing key            | Yes      | user-secrets       |
| `Jwt:ExpiryMinutes`        | Token lifetime, currently 60 | Yes      | appsettings.json   |
| `EncryptionSettings:Key`   | Encryption key               | Yes      | user-secrets       |
| Database connection string | SQL Server connection        | Yes      | TODO: setting name |

Never commit real secrets. Keep them in user-secrets for development.

---

## 14. CORS and frontend integration

- Program.cs currently allows the origin `http://localhost:3000`.
- The frontend origin and port are not final yet. TODO: confirm with the frontend developer.
- Recommended for the frontend in development: use `https://localhost:7163`, because HTTPS redirection can break the CORS preflight on plain http.
- On a `401` response, send the user back to login. Tokens last 60 minutes and cannot be refreshed.
- Use the `errors` object of a `400` response to show messages next to the matching form fields.
- Load category and skill ids from the API.

---

## 15. Project structure

```text
FreelanceRadar/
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
├── .dockerignore
├── .gitignore
└── FreelanceRadar.slnx
```

TODO: confirm the full folder list from the repository.

---

## 16. Testing

A test project exists at `tests/FreelanceRadar.Tests`. The commit history shows tests for the catalog endpoints (categories, skills, and skills catalog).

```powershell
dotnet test
```

TODO: test framework, current coverage, and which endpoint groups have tests.

---

## 17. Troubleshooting

| Symptom                       | Likely cause                                       | Fix                                                                    |
| ----------------------------- | -------------------------------------------------- | ---------------------------------------------------------------------- |
| 400 with an `errors` object   | Validation failed                                  | Read each message under its field key                                  |
| 400 with `detail`             | Malformed JSON, wrong type, or bad date format     | Check the body and use `yyyy-MM-dd` for dates                          |
| 401 on login                  | Wrong email or password                            | Use the same password you registered with                              |
| 401 on a protected call       | Missing, invalid, or expired token                 | Log in again and send `Authorization: Bearer <token>`                  |
| 403 on `/api/users/`          | The user is not Admin                              | Use an Admin account                                                   |
| 404 on `/me/experiences/{id}` | The item does not exist or belongs to another user | Check the id                                                           |
| 409 on register               | Email already registered                           | Use another email or log in                                            |
| CORS error in the browser     | Frontend origin is not allowed                     | Add the frontend origin in Program.cs and use `https://localhost:7163` |
| Scalar is not available       | App is not running in Development                  | Set the Development environment                                        |

---

## 18. Roadmap

Based on the gap between implemented features and the specification.

1. Authentication hardening: refresh tokens, logout, email verification, password reset, `isActive` check on login.
2. Profile completion: professional tracks, education, certifications, languages.
3. Opportunities: unified model, pagination, filtering, sorting.
4. Saved opportunities and application tracking.
5. CV upload and analysis workflow.
6. Platform connection records and honest status handling.
7. Matching, AI opportunity score, and proposal generator.
8. AI assistant, notifications, settings, and the radar dashboard.

---

## 19. Team and contributing

| Name          | Role               |
| ------------- | ------------------ |
| Anas El-Gayar | Backend developer  |
| TODO          | Frontend developer |
| TODO          | Software tester    |

Use conventional commit messages, for example `feat(AuthEndpoints): ...` or `test(catalog): ...`. TODO: branching and pull request rules.

---

## 20. License

TODO: choose a license.
