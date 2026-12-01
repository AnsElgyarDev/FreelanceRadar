# P2 Proposal Generator

## What was done

Implemented the AI proposal generator for P2 Group 5. The implementation adds persisted proposal generations and proposal versions, the strict JSON provider workflow, the three-step quick-question flow, edit and regenerate behavior, save behavior, and ownership checks.

## Spec lines relied on

- “Generate three distinct styles: Short & Direct, Creative & Persuasive, Detailed & Professional.”
- “If essential information is missing, the AI may ask approximately 4–5 short questions.”
- “Reuse confirmed information from Professional Context. Do not ask the same question repeatedly. Do not ask unnecessary questions when sufficient information exists.”
- “Prevent fabricated experience. Prevent fabricated skills. Prevent fabricated portfolio projects.”
- “Support storing generated and user-edited versions separately where needed.”
- “The backend must not submit proposals automatically.”
- “Store the exact final submitted proposal when the application is recorded.”
- “Copying is primarily a frontend action and does not require a backend endpoint.”

## Status machine

ProposalGeneration statuses:

- AwaitingAnswers: the provider returned questions and the generation was persisted without Proposal rows.
- AwaitingApproval: unapproved answers were persisted.
- Completed: approved answers were sent to the provider and generated Proposal rows were persisted.
- Failed: reserved for failed provider or persistence workflows.

## Quick-question flow

POST /api/proposals/generate with only OpportunityId calls the provider once using the strict JSON schema. The provider may return questions or the three proposals.

- First call without GenerationId: questions are persisted in QuestionsJson and status is AwaitingAnswers. No Proposal rows are created.
- Second call with GenerationId and Answers: AnswersJson is persisted, AnswersApproved remains false, status becomes AwaitingApproval, and no provider call occurs.
- Third call with GenerationId and ApproveAnswers true: approved answers are persisted and sent to the provider. Status becomes Completed and Proposal rows are created atomically.

Unapproved answers never reach the provider prompt.

## Three variants and versioning

The three styles are ShortDirect, CreativePersuasive and DetailedProfessional. They share the same ProposalGenerationId.

Version is the sequence per OpportunityId and Style:

- Initial generation creates Version 1 for each style.
- Editing creates a new row for the selected style with IsEdited true and Version plus one.
- The previous row status is changed to Superseded.
- Regeneration creates a new ProposalGeneration and three new Proposal rows, incrementing each style independently.

Get Proposal Versions finds every row for the source proposal's opportunity and style and orders by version.

## Fabrication guard

The provider prompt constrains use of only confirmed professional context, opportunity data, approved answers and instructions. The fabrication guard is prompt-level plus structural validation, not a semantic fact-check. The backend cannot reliably verify whether a proposal claim matches the user's real experience in code.

Structural validation requires valid JSON, exactly three variants, exactly the three supported styles, distinct non-empty content, and content at most 10,000 characters.

## Provider failure and persistence

Provider availability and provider output are checked before proposal persistence.

- NotConfigured, ProviderUnavailable or ProviderTimeout return Problem Details and write no generation or proposal rows.
- RateLimited and TokenOrUsageLimit return Problem Details with the provider status.
- InvalidResponse or ProviderRejectedRequest return Problem Details and write no generation or proposal rows.
- No partial proposal writes are allowed.

## Delete behavior

Proposal.OpportunityId and ProposalGeneration.OpportunityId use the same delete behavior as Application.OpportunityId: on deleting an Opportunity, set the foreign key to null with DeleteBehavior.SetNull. ApplicationConfiguration.cs and [Application.cs](/D:/FreelanceRadar/src/FreelanceRadar/Models/Application.cs:20) confirm this existing convention.

SQL Server verification found and resolved an earlier multiple-cascade-path issue for Proposal.UserId. Every Proposal always has a required GenerationId, and ProposalGeneration.UserId cascades from the user, so Proposal.UserId is now DeleteBehavior.NoAction while ProposalGeneration.UserId remains DeleteBehavior.Cascade. This was verified by applying all migrations to a throwaway SQL Server Express database and deleting a user: User, ProposalGenerations, Proposals, Conversations and Messages were removed while the Opportunity remained.

## Submitted proposal snapshot

The exact existing property is [SubmittedProposalSnapshot](/D:/FreelanceRadar/src/FreelanceRadar/Models/Application.cs:20).

It is written verbatim when an application is created at [ApplicationEndpoints.cs](/D:/FreelanceRadar/src/FreelanceRadar/Endpoints/ApplicationEndpoints.cs:193) and [ApplicationEndpoints.cs](/D:/FreelanceRadar/src/FreelanceRadar/Endpoints/ApplicationEndpoints.cs:286). It already exists, so this migration does not alter it.

Later proposal edits do not update an application snapshot.

## Validation and rate limiting

Proposal content uses max length 10,000, matching the existing Application.SubmittedProposalSnapshot convention. QuestionsJson and AnswersJson use max length 10,000. Additional instructions use max length 2,000.

The project has no existing ASP.NET Core rate-limiter convention. No package or framework was added. The proposal generate endpoint is not behind new rate limiting in this group.

## Copying and submission

Copying a proposal is a frontend action and has no backend endpoint, per Spec 13.5. The backend does not submit proposals automatically.

## Files changed

- Models/ProposalGeneration.cs
- Models/Proposal.cs
- Models/Enums.cs no change
- Dtos/ProposalDtos.cs
- Data/AppDbContext.cs
- Data/Configurations/ProposalGenerationConfiguration.cs
- Data/Configurations/ProposalConfiguration.cs
- Services/Ai/IProposalService.cs
- Services/Ai/ProposalService.cs
- Services/Ai/ProposalModels.cs
- Services/Ai/ProposalPromptBuilder.cs
- Endpoints/ProposalEndpoints.cs
- Migrations/20261201122004_AddProposalGenerator.cs
- Migrations/20261201122004_AddProposalGenerator.Designer.cs
- Migrations/AppDbContextModelSnapshot.cs
- Program.cs
- tests/FreelanceRadar.Tests/ProposalGeneratorTests.cs

## Endpoints

- POST /api/proposals/generate
- GET /api/proposals/{proposalId}
- GET /api/proposals/{proposalId}/versions
- PUT /api/proposals/{proposalId}
- POST /api/proposals/{proposalId}/regenerate
- POST /api/proposals/{proposalId}/save

Every endpoint requires authentication and the proposal or generation is checked against the JWT user ID.
