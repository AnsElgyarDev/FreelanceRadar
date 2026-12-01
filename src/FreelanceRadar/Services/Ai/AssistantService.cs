using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Models;

namespace FreelanceRadar.Services.Ai;

public sealed class AssistantService : IAssistantService
{
    private const int MaxTitleLength = 200;
    private const int MaxUserMessageLength = 4000;
    private const int MaxAssistantReplyLength = 10000;
    private const int MaxHistoryMessages = 20;
    private const int MaxHistoryCharacters = 12000;

    private readonly AppDbContext _db;
    private readonly IProfessionalContextService _context;
    private readonly IAiProvider _provider;

    public AssistantService(AppDbContext db, IProfessionalContextService context, IAiProvider provider)
    {
        _db = db;
        _context = context;
        _provider = provider;
    }

    public async Task<AssistantConversationResponse?> CreateConversationAsync(Guid userId, CreateAssistantConversationRequest request, CancellationToken cancellationToken)
    {
        var title = request.Title?.Trim();
        if (title is not null && title.Length > MaxTitleLength) return null;
        var conversation = new AssistantConversation
        {
            UserId = userId,
            Title = string.IsNullOrWhiteSpace(title) ? "New Conversation" : title
        };
        _db.AssistantConversations.Add(conversation);
        await _db.SaveChangesAsync(cancellationToken);
        return ToConversation(conversation);
    }

    public async Task<PagedResult<AssistantConversationResponse>> GetConversationsAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.AssistantConversations.AsNoTracking().Where(c => c.UserId == userId);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.UpdatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<AssistantConversationResponse>(items.Select(ToConversation).ToList(), page, pageSize, totalCount);
    }

    public async Task<PagedResult<AssistantMessageResponse>?> GetMessagesAsync(Guid userId, int conversationId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var ownsConversation = await _db.AssistantConversations.AsNoTracking()
            .AnyAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken);
        if (!ownsConversation) return null;

        var query = _db.AssistantMessages.AsNoTracking().Where(m => m.ConversationId == conversationId);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<AssistantMessageResponse>(items.Select(ToMessage).ToList(), page, pageSize, totalCount);
    }

    public async Task<AssistantMessageResponse?> SendMessageAsync(Guid userId, int conversationId, SendAssistantMessageRequest request, CancellationToken cancellationToken)
    {
        var content = request.Content?.Trim();
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxUserMessageLength) return null;

        var conversation = await _db.AssistantConversations
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken);
        if (conversation is null) return null;

        Opportunity? opportunity = null;
        if (request.OpportunityId is { } opportunityId)
        {
            opportunity = await _db.Opportunities.AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == opportunityId && o.IsActive, cancellationToken);
            if (opportunity is null) return null;
        }

        Proposal? proposal = null;
        if (request.ProposalId is { } proposalId)
        {
            proposal = await _db.Proposals.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == proposalId && p.UserId == userId, cancellationToken);
            if (proposal is null) return null;
        }

        var professionalContext = await _context.GetForUserAsync(userId, cancellationToken);
        var history = await _db.AssistantMessages.AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Take(MaxHistoryMessages)
            .ToListAsync(cancellationToken);
        history = history.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).ToList();

        var boundedHistory = new List<AssistantMessage>();
        var historyCharacters = 0;
        foreach (var message in history)
        {
            if (historyCharacters + message.Content.Length > MaxHistoryCharacters) break;
            boundedHistory.Add(message);
            historyCharacters += message.Content.Length;
        }

        var prompt = AssistantPromptBuilder.Build(professionalContext, opportunity, proposal, boundedHistory, content);
        var providerResult = await _provider.GenerateAsync(new AiProviderRequest(prompt, MaxAssistantReplyLength), cancellationToken);
        if (!providerResult.IsSuccess || string.IsNullOrWhiteSpace(providerResult.Content) || providerResult.Content.Length > MaxAssistantReplyLength)
            throw new AssistantProviderException(providerResult.Failure ?? AiProviderFailure.InvalidResponse);

        var reply = providerResult.Content.Trim();
        if (reply.Length == 0 || reply.Length > MaxAssistantReplyLength)
            throw new AssistantProviderException(AiProviderFailure.InvalidResponse);

        var now = DateTime.UtcNow;
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var userMessage = new AssistantMessage
        {
            ConversationId = conversationId,
            Role = AssistantMessageRole.User,
            Content = content,
            RelatedOpportunityId = request.OpportunityId,
            RelatedProposalId = request.ProposalId,
            CreatedAt = now,
            UpdatedAt = now
        };
        var assistantMessage = new AssistantMessage
        {
            ConversationId = conversationId,
            Role = AssistantMessageRole.Assistant,
            Content = reply,
            RelatedOpportunityId = request.OpportunityId,
            RelatedProposalId = request.ProposalId,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.AssistantMessages.AddRange(userMessage, assistantMessage);
        conversation.UpdatedAt = now;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToMessage(assistantMessage);
    }

    public async Task<bool> DeleteConversationAsync(Guid userId, int conversationId, CancellationToken cancellationToken)
    {
        var conversation = await _db.AssistantConversations
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken);
        if (conversation is null) return false;
        _db.AssistantConversations.Remove(conversation);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static AssistantConversationResponse ToConversation(AssistantConversation conversation) =>
        new(conversation.Id, conversation.Title, conversation.CreatedAt, conversation.UpdatedAt);

    private static AssistantMessageResponse ToMessage(AssistantMessage message) =>
        new(message.Id, message.ConversationId, message.Role.ToString(), message.Content,
            message.RelatedOpportunityId, message.RelatedProposalId, message.CreatedAt);
}

public sealed class AssistantProviderException : Exception
{
    public AiProviderFailure Failure { get; }

    public AssistantProviderException(AiProviderFailure failure) : base(failure.ToString())
    {
        Failure = failure;
    }
}
