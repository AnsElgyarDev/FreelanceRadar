# FreelanceRadar

Backend API for FreelanceRadar, a platform where freelancers build a profile with categories, skills, experiences and portfolios, and sign in with email and password.

![.NET](https://img.shields.io/badge/.NET-TODO-512BD4)
![License](https://img.shields.io/badge/license-TODO-lightgrey)
![Status](https://img.shields.io/badge/status-TODO-lightgrey)

## Table of Contents

1. [Overview](#overview)
2. [Key Features](#key-features)
3. [Architecture](#architecture)
4. [Tech Stack](#tech-stack)
5. [Database Design](#database-design)
6. [Authentication and Security](#authentication-and-security)
7. [API Documentation](#api-documentation)
8. [Validation](#validation)
9. [API Explorer](#api-explorer)
10. [Getting Started](#getting-started)
11. [Configuration Reference](#configuration-reference)
12. [CORS and Frontend Integration](#cors-and-frontend-integration)
13. [Project Structure](#project-structure)
14. [Testing](#testing)
15. [Troubleshooting](#troubleshooting)
16. [Roadmap](#roadmap)
17. [Team and Contributing](#team-and-contributing)
18. [License](#license)

## Overview

FreelanceRadar is a college team project. This repository contains the backend only. It exposes a JSON HTTP API built with ASP.NET Core Minimal APIs and stores data in SQL Server through Entity Framework Core.

The API is for:

- **Freelancers**, who register, sign in, and maintain a profile.
- **Frontend developers** on the team, who consume the API.

TODO: describe the intended audience beyond freelancers (for example clients or administrators), if the project has one.

## Key Features

- Register and sign in with email and password.
- JWT-based authentication.
- Password hashing with the ASP.NET Core Identity password hasher.
- A freelancer profile for the signed-in user (read and update).
- Category assignment for the signed-in user.
- Skill assignment for the signed-in user.
- Experience management for the signed-in user (list, create, update, delete).
- Portfolio management for the signed-in user (list, create, update, delete).
- A public catalog of categories and skills.
- A user listing and a current-user endpoint.
- A health check endpoint.
- Interactive API documentation with Scalar.

## Architecture

### Request flow

```mermaid
flowchart LR
    Client[Client] --> Pipeline[ASP.NET Core pipeline]
    Pipeline --> Auth[JWT authentication]
    Auth --> Endpoints[Minimal API endpoint groups]
    Endpoints --> EF[Entity Framework Core]
    EF --> DB[(SQL Server)]
```

TODO: add the intermediate layers (services, helpers, validators) once `Program.cs` and the endpoint files are provided.

### Endpoint groups

The API is organized into these groups, as shown in the endpoint list:

| Group                | Route prefix                     |
| -------------------- | -------------------------------- |
| Health               | `/health`                        |
| Catalog              | `/api/categories`, `/api/skills` |
| Profile              | `/api/profile/me`                |
| Profile: Experiences | `/api/profile/me/experiences`    |
| Profile: Portfolios  | `/api/profile/me/portfolios`     |
| Auth                 | `/api/auth`                      |
| Users                | `/api/users`                     |

### Folders and layers

| Folder / layer | Responsibility                                    |
| -------------- | ------------------------------------------------- |
| TODO           | TODO: provide the folder list from the repository |

### Design decisions

| Decision                                                                              | Reason                                      |
| ------------------------------------------------------------------------------------- | ------------------------------------------- |
| Minimal APIs                                                                          | TODO: confirm the team's reason             |
| Endpoints grouped by feature (Auth, Catalog, Profile, Experiences, Portfolios, Users) | TODO: confirm how groups are mapped in code |
| Helpers and services                                                                  | TODO: provide the helper and service files  |

## Tech Stack

| Package / technology                  | Purpose                    | Where used                     |
| ------------------------------------- | -------------------------- | ------------------------------ |
| .NET / ASP.NET Core Minimal APIs      | HTTP API framework         | TODO: version                  |
| Entity Framework Core                 | ORM and migrations         | TODO: package name and version |
| SQL Server                            | Relational database        | TODO: provider package         |
| JWT authentication                    | Token-based authentication | TODO: package name and version |
| ASP.NET Core Identity password hasher | Password hashing           | TODO: package name and version |
| Scalar                                | API documentation UI       | TODO: package name and version |

TODO: replace this table with the exact package list and versions from the `.csproj`.

## Database Design

The database is SQL Server, accessed through Entity Framework Core. The ERD contains ten tables.

### Tables and relationships

| Table                | Purpose                                                 | Relationships                                                                                                      |
| -------------------- | ------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------ |
| `Users`              | Account record for each user                            | Parent of `FreelancerProfiles`, `Experiences`, `Portfolios`, `RefreshTokens`, `UserCategories`, `UserSkills`       |
| `FreelancerProfiles` | Profile details of a user                               | Linked to `Users` through `UserId`. The ERD shows key symbols on both ends of this link, which suggests one-to-one |
| `Experiences`        | Work experience entries                                 | One-to-many from `Users`                                                                                           |
| `Portfolios`         | Portfolio projects                                      | One-to-many from `Users`                                                                                           |
| `RefreshTokens`      | Stored refresh tokens                                   | One-to-many from `Users`. The table also has a relationship to itself                                              |
| `Categories`         | Catalog of categories                                   | Parent of `UserCategories` and `SkillCategory`                                                                     |
| `Skills`             | Catalog of skills                                       | Parent of `UserSkills` and `SkillCategory`                                                                         |
| `UserCategories`     | Join table between users and categories                 | Many-to-many `Users` and `Categories`                                                                              |
| `UserSkills`         | Join table between users and skills, with extra columns | Many-to-many `Users` and `Skills`                                                                                  |
| `SkillCategory`      | Join table between skills and categories                | Many-to-many `Skills` and `Categories`                                                                             |

### Key columns

The ERD image shows only part of some tables. Columns below are the ones visible in the image.

**Users**

| Column         | Notes       |
| -------------- | ----------- |
| `Id`           | Primary key |
| `Email`        |             |
| `PasswordHash` |             |
| `Role`         |             |
| `IsActive`     |             |
| `LastLoginAt`  |             |
| `CreatedAt`    |             |

**FreelancerProfiles**

| Column                | Notes                            |
| --------------------- | -------------------------------- |
| `Id`                  | Primary key                      |
| `UserId`              | Reference to `Users`             |
| `FullName`            |                                  |
| `Headline`            |                                  |
| `Bio`                 |                                  |
| `Country`             |                                  |
| `YearsOfExperience`   |                                  |
| `ExperienceLevel`     |                                  |
| `PreferredBudgetMin`  |                                  |
| `PreferredBudgetMax`  |                                  |
| `PreferredCurrency`   |                                  |
| `PreferredBudgetType` | Name partly cut off in the image |

**Experiences**

| Column      | Notes                |
| ----------- | -------------------- |
| `Id`        | Primary key          |
| `UserId`    | Reference to `Users` |
| `Title`     |                      |
| `Company`   |                      |
| `StartDate` |                      |

**Portfolios**

| Column        | Notes                |
| ------------- | -------------------- |
| `Id`          | Primary key          |
| `UserId`      | Reference to `Users` |
| `Title`       |                      |
| `Description` |                      |
| `ProjectUrl`  |                      |

**RefreshTokens**

| Column        | Notes                |
| ------------- | -------------------- |
| `Id`          | Primary key          |
| `UserId`      | Reference to `Users` |
| `TokenHash`   |                      |
| `ExpiresAt`   |                      |
| `CreatedAt`   |                      |
| `CreatedByIp` |                      |

**Categories**

| Column | Notes       |
| ------ | ----------- |
| `Id`   | Primary key |
| `Name` |             |
| `Slug` |             |

**Skills**

| Column           | Notes       |
| ---------------- | ----------- |
| `Id`             | Primary key |
| `Name`           |             |
| `NormalizedName` |             |
| `IsActive`       |             |

**Join tables**

| Table            | Columns                                                                  |
| ---------------- | ------------------------------------------------------------------------ |
| `UserCategories` | `UserId`, `CategoryId` (both part of the key)                            |
| `UserSkills`     | `UserId`, `SkillId` (both part of the key), `Level`, `YearsOfExperience` |
| `SkillCategory`  | `SkillId`, `CategoryId` (both part of the key)                           |

TODO: provide the full column lists, data types, and constraints (from the entity classes or migrations) for the columns hidden in the ERD image.

### Entity relationship diagram

The diagram shows relationships only. Column types are not available.

```mermaid
erDiagram
    Users ||--|| FreelancerProfiles : has
    Users ||--o{ Experiences : has
    Users ||--o{ Portfolios : has
    Users ||--o{ RefreshTokens : has
    Users ||--o{ UserCategories : has
    Users ||--o{ UserSkills : has
    Categories ||--o{ UserCategories : has
    Categories ||--o{ SkillCategory : has
    Skills ||--o{ SkillCategory : has
    Skills ||--o{ UserSkills : has
```

## Authentication and Security

### Registration

Endpoint: `POST /api/auth/register`

TODO: describe the registration steps (request fields, duplicate email handling, role assignment, hashing, response) from the endpoint file.

### Login

Endpoint: `POST /api/auth/login`

TODO: describe the login steps (credential check, `IsActive` check, `LastLoginAt` update, token issuance, response) from the endpoint file.

### Passwords

| Item           | Value                                     |
| -------------- | ----------------------------------------- |
| Hashing        | ASP.NET Core Identity password hasher     |
| Stored in      | `Users.PasswordHash`                      |
| Password rules | TODO: minimum length and complexity rules |

### JWT

| Item               | Value                                         |
| ------------------ | --------------------------------------------- |
| Claims             | TODO                                          |
| Lifetime           | TODO                                          |
| Algorithm          | TODO                                          |
| Header format      | TODO: confirm `Authorization: Bearer <token>` |
| Behavior on expiry | TODO                                          |

### Roles and authorization

The `Users` table has a `Role` column. TODO: list the role values and which endpoints require which role.

### Secrets

The project uses user-secrets for local development. TODO: list the secret keys required.

## API Documentation

### Conventions

| Item         | Value                              |
| ------------ | ---------------------------------- |
| Base route   | `/api` (health check at `/health`) |
| JSON casing  | TODO                               |
| Timestamps   | TODO                               |
| Error format | TODO                               |

### Endpoint summary

| Method | Route                              | Auth | Success status | Description                                         |
| ------ | ---------------------------------- | ---- | -------------- | --------------------------------------------------- |
| GET    | `/health`                          | TODO | TODO           | Health check                                        |
| GET    | `/api/categories`                  | TODO | TODO           | List categories                                     |
| GET    | `/api/skills`                      | TODO | TODO           | List skills                                         |
| GET    | `/api/skills/catalog`              | TODO | TODO           | Skills catalog. TODO: difference from `/api/skills` |
| GET    | `/api/profile/me`                  | TODO | TODO           | Get the current user's profile                      |
| PUT    | `/api/profile/me`                  | TODO | TODO           | Update the current user's profile                   |
| PUT    | `/api/profile/me/categories`       | TODO | TODO           | Update the current user's categories                |
| PUT    | `/api/profile/me/skills`           | TODO | TODO           | Update the current user's skills                    |
| GET    | `/api/profile/me/experiences`      | TODO | TODO           | List the current user's experiences                 |
| POST   | `/api/profile/me/experiences`      | TODO | TODO           | Create an experience                                |
| PUT    | `/api/profile/me/experiences/{id}` | TODO | TODO           | Update an experience                                |
| DELETE | `/api/profile/me/experiences/{id}` | TODO | TODO           | Delete an experience                                |
| GET    | `/api/profile/me/portfolios`       | TODO | TODO           | List the current user's portfolios                  |
| POST   | `/api/profile/me/portfolios`       | TODO | TODO           | Create a portfolio                                  |
| PUT    | `/api/profile/me/portfolios/{id}`  | TODO | TODO           | Update a portfolio                                  |
| DELETE | `/api/profile/me/portfolios/{id}`  | TODO | TODO           | Delete a portfolio                                  |
| POST   | `/api/auth/register`               | TODO | TODO           | Register a user                                     |
| POST   | `/api/auth/login`                  | TODO | TODO           | Sign in                                             |
| GET    | `/api/users/me`                    | TODO | TODO           | Get the current user                                |
| GET    | `/api/users`                       | TODO | TODO           | List users                                          |

### Auth

Endpoints: `POST /api/auth/register`, `POST /api/auth/login`

TODO: request examples, response examples, and error cases.

### Catalog

Endpoints: `GET /api/categories`, `GET /api/skills`, `GET /api/skills/catalog`

TODO: response examples and the difference between `/api/skills` and `/api/skills/catalog`.

### Users

Endpoints: `GET /api/users/me`, `GET /api/users`

TODO: response examples, required role, and paging or filtering if any.

### Profile

Endpoints: `GET /api/profile/me`, `PUT /api/profile/me`, `PUT /api/profile/me/categories`, `PUT /api/profile/me/skills`

TODO: request examples, response examples, and error cases.

### Experiences

Endpoints: `GET`, `POST` on `/api/profile/me/experiences`; `PUT`, `DELETE` on `/api/profile/me/experiences/{id}`

TODO: request examples, response examples, and error cases.

### Portfolios

Endpoints: `GET`, `POST` on `/api/profile/me/portfolios`; `PUT`, `DELETE` on `/api/profile/me/portfolios/{id}`

TODO: request examples, response examples, and error cases.

## Validation

| Endpoint                               | Rules |
| -------------------------------------- | ----- |
| `POST /api/auth/register`              | TODO  |
| `POST /api/auth/login`                 | TODO  |
| `PUT /api/profile/me`                  | TODO  |
| `PUT /api/profile/me/categories`       | TODO  |
| `PUT /api/profile/me/skills`           | TODO  |
| `POST /api/profile/me/experiences`     | TODO  |
| `PUT /api/profile/me/experiences/{id}` | TODO  |
| `POST /api/profile/me/portfolios`      | TODO  |
| `PUT /api/profile/me/portfolios/{id}`  | TODO  |

TODO: provide the validation error response shape and an example.

## API Explorer

The project uses Scalar for interactive API documentation. The endpoint list is grouped by Catalog, Profile, Profile: Experiences, Profile: Portfolios, Auth, and Users, and a Models section lists the schemas.

| Step                   | Detail                                                                                                |
| ---------------------- | ----------------------------------------------------------------------------------------------------- |
| Scalar URL             | TODO: path and port                                                                                   |
| Authorize with a token | TODO: confirm the OpenAPI security scheme is configured                                               |
| First call             | Call `GET /health`, then `POST /api/auth/register`, then `POST /api/auth/login`. TODO: request bodies |

## Getting Started

### Prerequisites

- .NET SDK. TODO: version.
- SQL Server. TODO: edition and version.
- Git.
- The `dotnet-ef` tool, for applying migrations.

### Setup

```bash
git clone <TODO-repository-url>
cd <TODO-repository-folder>
dotnet restore
dotnet tool install --global dotnet-ef
```

### Configure secrets

Run these commands from the API project folder.

```bash
dotnet user-secrets init
dotnet user-secrets set "<TODO-key>" "<TODO-value>"
```

TODO: list every secret key and an example value.

### Apply migrations

```bash
dotnet ef database update
```

TODO: confirm that migrations are committed to the repository, and add `--project` and `--startup-project` if the solution has more than one project.

### Run

```bash
dotnet run
```

TODO: add the local URL and port, then open the Scalar URL from the [API Explorer](#api-explorer) section.

## Configuration Reference

| Setting                              | Meaning                                             | Example | Required |
| ------------------------------------ | --------------------------------------------------- | ------- | -------- |
| TODO: database connection string key | SQL Server connection used by Entity Framework Core | TODO    | TODO     |
| TODO: JWT signing key                | Secret used to sign tokens                          | TODO    | TODO     |
| TODO: other JWT settings             | Issuer, audience, lifetime if configured            | TODO    | TODO     |
| TODO: CORS settings                  | Allowed origins if configured                       | TODO    | TODO     |

## CORS and Frontend Integration

TODO: describe the CORS policy (allowed origins, headers, methods) from `Program.cs`.

TODO: confirm how the frontend should send the token. The expected format is `Authorization: Bearer <token>`.

## Project Structure

TODO: paste the repository tree (for example the output of `tree`) to fill this section.

## Testing

TODO: state whether automated tests exist and how to run them.

Manual testing: use the Scalar interface described in [API Explorer](#api-explorer).

## Troubleshooting

| Status / symptom          | General meaning                                                 | Cause in this project                                             | Fix  |
| ------------------------- | --------------------------------------------------------------- | ----------------------------------------------------------------- | ---- |
| 400 Bad Request           | The request failed validation or is malformed                   | TODO                                                              | TODO |
| 401 Unauthorized          | The token is missing, invalid, or expired                       | TODO                                                              | TODO |
| 403 Forbidden             | The user lacks the required role                                | TODO                                                              | TODO |
| 404 Not Found             | The route or resource does not exist                            | TODO                                                              | TODO |
| 409 Conflict              | The request conflicts with existing data                        | TODO: confirm whether register returns this for a duplicate email | TODO |
| Browser CORS error        | The origin is not allowed by the server                         | TODO                                                              | TODO |
| Database connection error | The connection string is missing or SQL Server is not reachable | TODO                                                              | TODO |

## Roadmap

| Item                    | Status  | Notes                                                                                             |
| ----------------------- | ------- | ------------------------------------------------------------------------------------------------- |
| Refresh token endpoints | Planned | The `RefreshTokens` table exists in the database, but no refresh endpoint is in the endpoint list |

TODO: add other items only if they are missing from the code.

## Team and Contributing

- Team members: TODO
- Supervisor: TODO
- Contribution guidelines: TODO

## License

TODO: choose a license and add a `LICENSE` file.
