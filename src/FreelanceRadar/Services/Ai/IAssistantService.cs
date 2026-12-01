using FreelanceRadar.Dtos;

namespace FreelanceRadar.Services.Ai;

public interface IAssistantService
{
    Task<AssistantConversationResponse?> CreateConversationAsync(Guid userId, CreateAssistantConversationRequest request, CancellationToken cancellationToken);
    Task<PagedResult<AssistantConversationResponse>> GetConversationsAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken);
    Task<PagedResult<AssistantMessageResponse>?> GetMessagesAsync(Guid userId, int conversationId, int page, int pageSize, CancellationToken cancellationToken);
    Task<AssistantMessageResponse?> SendMessageAsync(Guid userId, int conversationId, SendAssistantMessageRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteConversationAsync(Guid userId, int conversationId, CancellationToken cancellationToken);
}
