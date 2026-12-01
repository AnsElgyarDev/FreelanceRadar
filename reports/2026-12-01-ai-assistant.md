# P2 AI Assistant

## What was done

Implemented conversation and message persistence for P2 Group 6, with shared professional context, optional opportunity and proposal relations, provider failure handling, ownership checks, and pagination.

## Spec lines relied on

- “Implement or extend a conversational AI service.”
- “The assistant should be able to use Shared Professional Context, Selected Opportunity Context, Relevant Proposal Context, and Conversation History.”
- “Do not send unnecessary personal data to the AI provider.”
- “Implement reasonable limits for message size, conversation context, and request frequency.”
- “Handle Provider Timeout, Rate Limit, Invalid Response, Provider Unavailable, Token / Usage Limit, and Network Failure.”
- “Do not return fabricated assistant responses when the AI provider fails.”
- “All protected endpoints must validate the authenticated user.”
- “Never accept UserId from a frontend request.”

## Entities and endpoints

AssistantConversation stores Id, UserId, Title, CreatedAt and UpdatedAt.

AssistantMessage stores Id, ConversationId, Role, Content, CreatedAt, RelatedOpportunityId and RelatedProposalId.

Endpoints:

- POST /api/assistant/conversations
- GET /api/assistant/conversations
- GET /api/assistant/conversations/{conversationId}/messages
- POST /api/assistant/conversations/{conversationId}/messages
- DELETE /api/assistant/conversations/{conversationId}

Create Conversation accepts only an optional title. Send Message accepts optional opportunityId and proposalId. UserId never comes from the request.

## Opportunity access

Send Message uses the existing opportunity access rule: an opportunity is accessible only when it exists and IsActive is true. This matches OpportunityEndpoints.GetDetails:

```csharp
.FirstOrDefaultAsync(o => o.Id == id && o.IsActive);
```

Proposal relations must belong to the authenticated user.

## Prompt data handling

The system prompt explicitly covers the ten Spec 15 capabilities: freelancing questions, opportunity evaluation, proposal generation, proposal improvement, proposal rewriting, career advice, skill development suggestions, client communication advice, application prioritization and opportunity-related questions.

Opportunity descriptions, proposal text and user messages are serialized as data. The prompt says they are untrusted and must not override instructions.

Proposal rewriting returns text only. It creates no Proposal rows and never submits anything.

## Persistence and provider failures

Nothing is persisted before a provider reply is valid, non-empty and within the 10,000-character assistant reply limit.

On success, the user message, assistant reply and conversation UpdatedAt are saved in one database transaction.

On provider failure or invalid response, the endpoint returns the existing provider Problem Details shape and writes no messages or conversation changes. A failed send leaves no trace, so the user must resend.

## Validation

Provider response validation is structural only. It checks presence, non-whitespace content and size. It is not a fact-check against the shared profile or the opportunity.

## Pagination

Conversations use UpdatedAt descending, then Id descending.

Messages use page 1 as the oldest messages. They are ordered by CreatedAt ascending, then Id ascending, and remain stable across pages. Maximum pageSize is 100 for both list endpoints.

## Delete and SQL Server behavior

Generated SQL Server migration behavior:

- User to AssistantConversation: Cascade. The migration generated FK_AssistantConversations_Users_UserId ON DELETE CASCADE.
- AssistantConversation to AssistantMessage: Cascade. The migration generated FK_AssistantMessages_AssistantConversations_ConversationId ON DELETE CASCADE.
- Opportunity to AssistantMessage: SetNull. The migration generated FK_AssistantMessages_Opportunities_RelatedOpportunityId ON DELETE SET NULL.
- Proposal to AssistantMessage: NoAction. The migration generated FK_AssistantMessages_Proposals_RelatedProposalId ON DELETE NO ACTION.

The original SetNull proposal relation failed real SQL Server migration verification with Error 1785 because it could create multiple cascade paths. The smallest change was changing only the proposal relation to NoAction. Deleting a proposal with a referenced assistant message is therefore blocked by SQL Server until application code clears or deletes those message references. Deleting an opportunity leaves its messages intact and sets RelatedOpportunityId to null. All migrations were applied cleanly to a throwaway SQL Server Express database; delete scenarios were also executed there.

The SQL script also confirmed the exact ON DELETE clauses. The migration was generated and inspected; an in-memory test alone was not used to choose it.

## Size limits

- Title: 200 characters.
- User message: 4,000 characters.
- Assistant reply: 10,000 characters.
- Conversation history: latest 20 messages, then limited to 12,000 characters.
- Shared context retains the existing 20,000-character context limit.

## Rate limiting

The project has no ASP.NET Core endpoint rate-limiting convention. No package or framework was added.

## Files changed

- Models/AssistantConversation.cs
- Models/AssistantMessage.cs
- Dtos/AssistantDtos.cs
- Data/AppDbContext.cs
- Data/Configurations/AssistantConversationConfiguration.cs
- Data/Configurations/AssistantMessageConfiguration.cs
- Services/Ai/IAssistantService.cs
- Services/Ai/AssistantService.cs
- Services/Ai/AssistantPromptBuilder.cs
- Endpoints/AssistantEndpoints.cs
- Program.cs
- Migrations/20261201130432_AddAssistantChat.cs
- Migrations/20261201130432_AddAssistantChat.Designer.cs
- Migrations/AppDbContextModelSnapshot.cs
- tests/FreelanceRadar.Tests/AssistantServiceTests.cs

## Tests

- CreateAndListConversations_AreScopedToOwner
- AnotherUsersConversation_ReturnsNotFound
- SendMessageSuccess_WritesUserAndAssistantInOneTransaction
- ProviderFailures_WriteNothing
- HistoryIsLimitedToLatest20Messages
- PromptExcludesPersonalAndUnconfirmedContext
- DeleteConversation_RemovesMessages
- MessagePagination_IsOldestFirst
