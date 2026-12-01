using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Models;
using FreelanceRadar.Services.Ai;

namespace FreelanceRadar.Tests;

public class AssistantServiceTests
{
    private sealed class FakeProvider : IAiProvider
    {
        public Queue<AiProviderResult> Results { get; } = new();
        public List<string> Prompts { get; } = new();

        public Task<AiProviderResult> GenerateAsync(AiProviderRequest request, CancellationToken cancellationToken)
        {
            Prompts.Add(request.Prompt);
            return Task.FromResult(Results.Count == 0
                ? AiProviderResult.Failed(AiProviderFailure.InvalidResponse)
                : Results.Dequeue());
        }
    }

    private sealed class TestContext : IProfessionalContextService
    {
        public Task<ProfessionalContext?> GetForUserAsync(Guid userId, CancellationToken cancellationToken)
            => Task.FromResult<ProfessionalContext?>(new ProfessionalContext(
                new ProfessionalProfileContext("Developer", "Confirmed bio", 3m, "Mid", null, null, null, null, null, "Any"),
                Array.Empty<ProfessionalTrackContext>(),
                new[] { new ProfessionalSkillContext("C#", "Advanced") },
                Array.Empty<ProfessionalExperienceContext>(),
                Array.Empty<ProfessionalPortfolioContext>(),
                Array.Empty<ProfessionalEducationContext>(),
                Array.Empty<ProfessionalCertificationContext>(),
                Array.Empty<ProfessionalLanguageContext>(),
                Array.Empty<ProfessionalPreferenceContext>(),
                Array.Empty<string>(),
                false));
    }

    private static async Task<(AppDbContext Db, AssistantService Service, FakeProvider Provider)> CreateAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        var db = new AppDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync(CreateSchema);
        var provider = new FakeProvider();
        return (db, new AssistantService(db, new TestContext(), provider), provider);
    }

    private const string CreateSchema = @"
CREATE TABLE Users (Id TEXT NOT NULL PRIMARY KEY, Email TEXT NOT NULL, PasswordHash TEXT NOT NULL, Role TEXT NOT NULL, IsEmailVerified INTEGER NOT NULL, AccountStatus TEXT NOT NULL, ProfilePhotoUrl TEXT NULL, LastLoginAt TEXT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE Opportunities (Id INTEGER NOT NULL PRIMARY KEY, ExternalOpportunityId TEXT NULL, PlatformId INTEGER NULL, Title TEXT NOT NULL, Description TEXT NOT NULL, ProjectUrl TEXT NULL, BudgetType TEXT NOT NULL, BudgetMin REAL NULL, BudgetMax REAL NULL, Currency TEXT NULL, ExperienceLevel TEXT NULL, CategoryId INTEGER NULL, ClientId INTEGER NULL, PublishedAt TEXT NULL, CollectedAt TEXT NOT NULL, LastUpdatedAt TEXT NOT NULL, SourceType TEXT NOT NULL, DataStatus TEXT NOT NULL, IsActive INTEGER NOT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE ProposalGenerations (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, OpportunityId INTEGER NULL, AdditionalInstructions TEXT NULL, QuestionsJson TEXT NULL, AnswersJson TEXT NULL, AnswersApproved INTEGER NOT NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE Proposals (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, OpportunityId INTEGER NULL, GenerationId INTEGER NOT NULL, Style TEXT NOT NULL, Content TEXT NOT NULL, Version INTEGER NOT NULL, IsEdited INTEGER NOT NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE AssistantConversations (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, Title TEXT NOT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE AssistantMessages (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ConversationId INTEGER NOT NULL, Role TEXT NOT NULL, Content TEXT NOT NULL, RelatedOpportunityId INTEGER NULL, RelatedProposalId INTEGER NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
";

    [Fact]
    public async Task CreateAndListConversations_AreScopedToOwner()
    {
        var (db, service, _) = await CreateAsync();
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = owner, Email = "owner@test.com", PasswordHash = "x" },
            new User { Id = other, Email = "other@test.com", PasswordHash = "x" });
        await db.SaveChangesAsync();

        await service.CreateConversationAsync(owner, new CreateAssistantConversationRequest("Owner"), CancellationToken.None);
        await service.CreateConversationAsync(other, new CreateAssistantConversationRequest("Other"), CancellationToken.None);

        var ownerList = await service.GetConversationsAsync(owner, 1, 20, CancellationToken.None);
        Assert.Single(ownerList.Items);
        Assert.Equal("Owner", ownerList.Items[0].Title);
    }

    [Fact]
    public async Task AnotherUsersConversation_ReturnsNotFound()
    {
        var (db, service, _) = await CreateAsync();
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = owner, Email = "owner@test.com", PasswordHash = "x" },
            new User { Id = other, Email = "other@test.com", PasswordHash = "x" });
        await db.SaveChangesAsync();

        var conversation = await service.CreateConversationAsync(owner, new CreateAssistantConversationRequest("Owner"), CancellationToken.None);
        Assert.Null(await service.SendMessageAsync(other, conversation!.Id,
            new SendAssistantMessageRequest("Hello", null, null), CancellationToken.None));
    }

    [Fact]
    public async Task SendMessageSuccess_WritesUserAndAssistantInOneTransaction()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "owner@test.com", PasswordHash = "x" });
        await db.SaveChangesAsync();
        var conversation = await service.CreateConversationAsync(userId, new CreateAssistantConversationRequest("Chat"), CancellationToken.None);
        provider.Results.Enqueue(AiProviderResult.Success("Assistant reply"));

        var reply = await service.SendMessageAsync(userId, conversation!.Id,
            new SendAssistantMessageRequest("User question", null, null), CancellationToken.None);

        Assert.NotNull(reply);
        Assert.Equal(2, await db.AssistantMessages.CountAsync(m => m.ConversationId == conversation.Id));
        Assert.Equal(AssistantMessageRole.User,
            (await db.AssistantMessages.OrderBy(m => m.Id).FirstAsync()).Role);
    }

    [Fact]
    public async Task ProviderFailures_WriteNothing()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "owner@test.com", PasswordHash = "x" });
        await db.SaveChangesAsync();
        var conversation = await service.CreateConversationAsync(userId, new CreateAssistantConversationRequest("Chat"), CancellationToken.None);

        foreach (var failure in new[] { AiProviderFailure.NotConfigured, AiProviderFailure.ProviderUnavailable, AiProviderFailure.ProviderTimeout, AiProviderFailure.RateLimited, AiProviderFailure.InvalidResponse })
        {
            provider.Results.Enqueue(AiProviderResult.Failed(failure));
            await Assert.ThrowsAsync<AssistantProviderException>(() => service.SendMessageAsync(userId, conversation!.Id,
                new SendAssistantMessageRequest("Question", null, null), CancellationToken.None));
        }

        Assert.Equal(0, await db.AssistantMessages.CountAsync());
        Assert.NotNull(await db.AssistantConversations.FindAsync(conversation!.Id));
    }

    [Fact]
    public async Task HistoryIsLimitedToLatest20Messages()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "owner@test.com", PasswordHash = "x" });
        await db.SaveChangesAsync();
        var conversation = await service.CreateConversationAsync(userId, new CreateAssistantConversationRequest("Chat"), CancellationToken.None);

        var now = DateTime.UtcNow;
        for (var i = 0; i < 30; i++)
        {
            db.AssistantMessages.Add(new AssistantMessage
            {
                ConversationId = conversation!.Id,
                Role = i % 2 == 0 ? AssistantMessageRole.User : AssistantMessageRole.Assistant,
                Content = $"Message-{i}",
                CreatedAt = now.AddSeconds(i),
                UpdatedAt = now.AddSeconds(i)
            });
        }
        await db.SaveChangesAsync();
        provider.Results.Enqueue(AiProviderResult.Success("Reply"));

        await service.SendMessageAsync(userId, conversation!.Id,
            new SendAssistantMessageRequest("Newest", null, null), CancellationToken.None);

        var prompt = provider.Prompts.Single();
        Assert.DoesNotContain("Message-9", prompt);
        Assert.Contains("Message-29", prompt);
    }

    [Fact]
    public async Task PromptExcludesPersonalAndUnconfirmedContext()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "owner@test.com", PasswordHash = "x", ProfilePhotoUrl = "secret-photo" });
        await db.SaveChangesAsync();
        var conversation = await service.CreateConversationAsync(userId, new CreateAssistantConversationRequest("Chat"), CancellationToken.None);
        provider.Results.Enqueue(AiProviderResult.Success("Reply"));

        await service.SendMessageAsync(userId, conversation!.Id,
            new SendAssistantMessageRequest("Question", null, null), CancellationToken.None);

        var prompt = provider.Prompts.Single();
        Assert.DoesNotContain("owner@test.com", prompt);
        Assert.DoesNotContain("secret-photo", prompt);
        Assert.DoesNotContain("Unconfirmed", prompt);
    }

    [Fact]
    public async Task DeleteConversation_RemovesMessages()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "owner@test.com", PasswordHash = "x" });
        await db.SaveChangesAsync();
        var conversation = await service.CreateConversationAsync(userId, new CreateAssistantConversationRequest("Chat"), CancellationToken.None);
        provider.Results.Enqueue(AiProviderResult.Success("Reply"));
        await service.SendMessageAsync(userId, conversation!.Id, new SendAssistantMessageRequest("Hello", null, null), CancellationToken.None);

        Assert.True(await service.DeleteConversationAsync(userId, conversation!.Id, CancellationToken.None));
        Assert.Equal(0, await db.AssistantMessages.CountAsync());
    }

    [Fact]
    public async Task MessagePagination_IsOldestFirst()
    {
        var (db, service, _) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "owner@test.com", PasswordHash = "x" });
        await db.SaveChangesAsync();
        var conversation = await service.CreateConversationAsync(userId, new CreateAssistantConversationRequest("Chat"), CancellationToken.None);

        var now = DateTime.UtcNow;
        db.AssistantMessages.AddRange(
            new AssistantMessage { ConversationId = conversation!.Id, Role = AssistantMessageRole.User, Content = "Oldest", CreatedAt = now, UpdatedAt = now },
            new AssistantMessage { ConversationId = conversation.Id, Role = AssistantMessageRole.Assistant, Content = "Middle", CreatedAt = now.AddSeconds(1), UpdatedAt = now.AddSeconds(1) },
            new AssistantMessage { ConversationId = conversation.Id, Role = AssistantMessageRole.User, Content = "Newest", CreatedAt = now.AddSeconds(2), UpdatedAt = now.AddSeconds(2) });
        await db.SaveChangesAsync();

        var page = await service.GetMessagesAsync(userId, conversation.Id, 1, 2, CancellationToken.None);

        Assert.Equal("Oldest", page!.Items[0].Content);
        Assert.Equal("Middle", page.Items[1].Content);
    }
}
