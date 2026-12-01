# Smart Prioritization

## What was done

Added deterministic smart prioritization for active opportunities. The service ranks the full authenticated user's result set before pagination and assigns a stable rank.

Platform eligibility is separate from the priority score. It is reported as Eligible, Ineligible, or Unknown. Platform-specific application limits are not assumed and remain NotVerified unless verified data exists.

## Files changed

- src/FreelanceRadar/Dtos/PrioritizationDtos.cs
- src/FreelanceRadar/Endpoints/PrioritizationEndpoints.cs
- src/FreelanceRadar/Services/Ai/IPrioritizationService.cs
- src/FreelanceRadar/Services/Ai/PrioritizationCalculator.cs
- src/FreelanceRadar/Services/Ai/PrioritizationModels.cs
- src/FreelanceRadar/Services/Ai/PrioritizationService.cs
- src/FreelanceRadar/Services/Ai/IOpportunityIntelligenceService.cs
- src/FreelanceRadar/Services/Ai/OpportunityIntelligenceService.cs
- src/FreelanceRadar/Program.cs
- tests/FreelanceRadar.Tests/PrioritizationTests.cs

Commit: feat(ai): add smart prioritization

## Endpoints

- GET /api/opportunities/prioritized? page=1&pageSize=20
- GET /api/opportunities/{opportunityId}/priority

Both require authentication.

## Swagger testing

Authorize with a bearer token or test user header, then call GET /api/opportunities/prioritized. Use page and pageSize values from 1 to 100. To test a detail, call GET /api/opportunities/{opportunityId}/priority with an active opportunity id owned by the environment fixture user.

## Design choices

The priority weights are implementation choices, not values from Spec section 11:

- Match Score: 40%
- AI Opportunity Score: 40%
- Client History: 8%
- Budget Fairness: 6%
- Project Clarity: 6%

Platform Eligibility is excluded from the weights and is returned separately.

The AI Opportunity Score already includes Client Hiring Rate, Budget Fairness, and Project Clarity in Group 3. The extra client-history, budget-fairness, and project-clarity inputs are intentionally small because they overlap with that score. Available scores are normalized across available weights; missing inputs do not receive zero.

The priority label bands are also implementation choices:

- LowPriority: 0-49
- ConsiderPriority: 50-69
- StrongPriority: 70-84
- ExcellentPriority: 85-100

## Risks and assumptions

- Unverified platform application limits remain NotVerified; no universal limits are invented.
- Eligibility uses existing platform and UserPlatformConnection records. Missing or unknown connection evidence returns Unknown.
- The ranked result set is computed before page slicing so ranks remain stable across pages.
- AI provider calls are intentionally not used by prioritization. Group 3 can provide deterministic opportunity scores and evidence.

## Next step

P2 Group 5: AI Proposal Generator.
