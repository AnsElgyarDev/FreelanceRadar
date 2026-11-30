# P2 - AI Integration

## WHAT P2 IS

P2 adds provider infrastructure and AI-assisted features for P1 opportunity and professional-profile data. P2 must return only real provider results or explicit failure statuses.

P2 does not enable real CV extraction. CV extraction remains P3.

## GROUPS, IN THIS ORDER

### 1. AI Provider Layer and Configuration

- Provider-neutral interface.
- Environment variables or secure configuration providers only.
- Timeouts, cancellation, retry limits, and rate limiting.
- Explicit provider timeout, unavailable, invalid-response, and token/usage-limit failures.
- No provider key or secret in source or committed configuration.
- No NuGet packages without approval.

This group has no public route; it provides infrastructure for later P2 groups.

### 2. Shared Professional Context

- Build context only for the authenticated user.
- Use confirmed profile, tracks, skills, experience, projects, education, certifications, languages, and preferences.
- Exclude unconfirmed CV extraction.
- Redact and limit context before sending it to a provider.
- Use the same context for proposals and assistant conversations.

This group has no public context endpoint.

### 3. Opportunity and Client Intelligence

- AI Opportunity Score: 0–100.
- Normalized weights when factors are unavailable.
- Coverage/confidence, missing factors, and factor breakdown.
- Client hiring history, reliability evidence, budget fairness, and project clarity.
- Never invent statistics or label a client fraudulently.
- Distinguish missing information from a genuine mismatch.

#### Proposed P2 routes

These routes are proposed for this project style; they are not specified by name or route in Spec.md.

- `GET /api/intelligence/opportunities/{opportunityId:int}/score`
- `GET /api/intelligence/opportunities/{opportunityId:int}/factors`
- `GET /api/intelligence/opportunities/{opportunityId:int}/client`

Possible response fields include `OpportunityId`, `Score`, `Rating`, `IsComplete`, `CoveragePercentage`, `Factors`, `MissingFactors`, and `Summary`.

### 4. Smart Prioritization

- Deterministically combine match score, opportunity score, client history, budget fairness, project clarity, and verified eligibility.
- Do not call a provider.
- Never invent platform application limits.
- Return priority score/rank, label, reasons, eligibility, and missing information.
- Keep AI priority separate from platform eligibility.

#### Proposed P2 routes

- `GET /api/opportunities/prioritized`
- `GET /api/opportunities/{opportunityId:int}/priority`

Both routes require authentication and paginate or limit results where appropriate.

### 5. AI Proposal Generator

- Generate Short & Direct, Creative & Persuasive, and Detailed & Professional variants.
- Use the opportunity and shared confirmed professional context.
- Ask 4–5 short questions only when essential information is missing.
- Prevent fabricated experience, skills, and portfolio projects.
- Support editing, regeneration, versions, and saving.
- Never submit a proposal automatically.
- Preserve the exact submitted snapshot separately.

#### Proposed P2 routes

- `POST /api/proposals/generate`
- `GET /api/proposals/{proposalId:int}`
- `PUT /api/proposals/{proposalId:int}`
- `POST /api/proposals/{proposalId:int}/regenerate`
- `GET /api/proposals/{proposalId:int}/versions`
- `POST /api/proposals/{proposalId:int}/save`

Routes marked here are proposed, not Spec routes.

### 6. AI Freelance Assistant

- Create and list conversations.
- Get and send conversation messages.
- Support opportunity and proposal context.
- Apply message, history, and frequency limits.
- Ownership-check every conversation and message.
- Delete conversations if supported.
- Use the shared professional context.
- Never fabricate an assistant response after provider failure.

#### Proposed P2 routes

- `POST /api/assistant/conversations`
- `GET /api/assistant/conversations`
- `GET /api/assistant/conversations/{conversationId:int}/messages`
- `POST /api/assistant/conversations/{conversationId:int}/messages`
- `DELETE /api/assistant/conversations/{conversationId:int}`

Routes marked here are proposed, not Spec routes.

## HOW WE WORK

1. Add one P2 group at a time.
2. Review entities, migrations, DTOs, services, endpoints, validation, and tests together.
3. Use EF Core for persistence and one migration per logical entity change.
4. Keep DTOs separate from database entities.
5. Filter every user resource by the JWT user id.
6. Build with `dotnet build` before committing.
7. Test ownership, pagination, validation, provider failure, timeout, and missing data in Swagger.
8. Commit each logical unit using `type(scope): short description`.
9. Save a report under `reports/<date>-<step>.md` after each major step.

## IMPORTANT

- Use environment variables or secure configuration providers for secrets.
- No new NuGet package without approval.
- CV extraction is stubbed and remains P3.
- No fake provider responses or fabricated match, client, proposal, prioritization, or assistant output.
- Proposal, assistant, score, and prioritization data must be scoped to the authenticated user.
- Every P2 list endpoint must be paginated.
- AI provider calls must use cancellation and a timeout.
- Raw provider output must not be returned without validation.
