using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using FreelanceRadar.Data;
using FreelanceRadar.Dtos;
using FreelanceRadar.Models;
using FreelanceRadar.Services.Ai;

namespace FreelanceRadar.Tests;

public class ProposalGeneratorTests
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

        public void EnqueueJson(string mode)
        {
            if (mode == "questions")
            {
                Results.Enqueue(AiProviderResult.Success("""
                {"mode":"questions","questions":[{"key":"similar","question":"Have you completed a similar project?"},{"key":"technology","question":"What is your experience with the required technology?"},{"key":"approach","question":"How would you approach implementation?"},{"key":"timeline","question":"What is your expected delivery time?"}] ,"proposals":[]}
                """));
            }
            else
            {
                Results.Enqueue(AiProviderResult.Success("""
                {"mode":"proposals","questions":[],"proposals":[{"style":"ShortDirect","content":"Short direct proposal"},{"style":"CreativePersuasive","content":"Creative persuasive proposal"},{"style":"DetailedProfessional","content":"Detailed professional proposal"}]}
                """));
            }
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

    private static async Task<(AppDbContext Db, ProposalService Service, FakeProvider Provider)> CreateAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        var db = new AppDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync(CreateMinimalSchema);
        var provider = new FakeProvider();
        var service = new ProposalService(db, new TestContext(), provider);
        return (db, service, provider);
    }

    private const string CreateMinimalSchema = @"
CREATE TABLE Users (Id TEXT NOT NULL PRIMARY KEY, Email TEXT NOT NULL, PasswordHash TEXT NOT NULL, Role TEXT NOT NULL, IsEmailVerified INTEGER NOT NULL, AccountStatus TEXT NOT NULL, ProfilePhotoUrl TEXT NULL, LastLoginAt TEXT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE Opportunities (Id INTEGER NOT NULL PRIMARY KEY, ExternalOpportunityId TEXT NULL, PlatformId INTEGER NULL, Title TEXT NOT NULL, Description TEXT NOT NULL, ProjectUrl TEXT NULL, BudgetType TEXT NOT NULL, BudgetMin REAL NULL, BudgetMax REAL NULL, Currency TEXT NULL, ExperienceLevel TEXT NULL, CategoryId INTEGER NULL, ClientId INTEGER NULL, PublishedAt TEXT NULL, CollectedAt TEXT NOT NULL, LastUpdatedAt TEXT NOT NULL, SourceType TEXT NOT NULL, DataStatus TEXT NOT NULL, IsActive INTEGER NOT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE OpportunitySkills (OpportunityId INTEGER NOT NULL, SkillId INTEGER NOT NULL, IsRequired INTEGER NOT NULL, MinimumLevel TEXT NULL, PRIMARY KEY (OpportunityId, SkillId));
CREATE TABLE Skills (Id INTEGER NOT NULL PRIMARY KEY, Name TEXT NOT NULL, NormalizedName TEXT NOT NULL, IsActive INTEGER NOT NULL);
CREATE TABLE ProposalGenerations (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, OpportunityId INTEGER NULL, AdditionalInstructions TEXT NULL, QuestionsJson TEXT NULL, AnswersJson TEXT NULL, AnswersApproved INTEGER NOT NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE Proposals (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, OpportunityId INTEGER NULL, GenerationId INTEGER NOT NULL, Style TEXT NOT NULL, Content TEXT NOT NULL, Version INTEGER NOT NULL, IsEdited INTEGER NOT NULL, Status TEXT NOT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE TABLE Applications (Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, OpportunityId INTEGER NULL, PlatformId INTEGER NULL, ProjectTitleSnapshot TEXT NOT NULL, ProjectDescriptionSnapshot TEXT NULL, ProjectUrl TEXT NULL, BudgetMinSnapshot REAL NULL, BudgetMaxSnapshot REAL NULL, CurrencySnapshot TEXT NULL, BudgetTypeSnapshot TEXT NULL, ApplicationDate TEXT NOT NULL, SubmittedProposalSnapshot TEXT NULL, Status TEXT NOT NULL, SourceType TEXT NOT NULL, StatusSource TEXT NOT NULL, LastStatusUpdateAt TEXT NOT NULL, Notes TEXT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
";

    [Fact]
    public async Task ThreeStepQuestions_StoreAnswersAndRequireApprovalBeforeProvider()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "test@test.com", PasswordHash = "x" });
        db.Opportunities.Add(new Opportunity { Id = 1, Title = "Test", Description = "Test project", IsActive = true, BudgetType = OpportunityBudgetType.Fixed });
        await db.SaveChangesAsync();

        provider.EnqueueJson("questions");
        var first = await service.GenerateAsync(userId, new ProposalGenerateRequest(1, null, null, null, null), CancellationToken.None);
        Assert.NotNull(first);
        Assert.Equal("AwaitingAnswers", first.Status);
        Assert.Single(db.ProposalGenerations.Local);

        var answers = await service.GenerateAsync(userId,
            new ProposalGenerateRequest(null, first.GenerationId,
                new Dictionary<string, string> { ["similar"] = "I completed a similar project." }, false, null),
            CancellationToken.None);
        Assert.NotNull(answers);
        Assert.Equal("AwaitingApproval", answers.Status);
        Assert.DoesNotContain(provider.Prompts, p => p.Contains("I completed a similar project", StringComparison.OrdinalIgnoreCase));

        provider.EnqueueJson("proposals");
        var approved = await service.GenerateAsync(userId,
            new ProposalGenerateRequest(null, first.GenerationId, null, true, null), CancellationToken.None);
        Assert.NotNull(approved);
        Assert.Equal("Completed", approved.Status);
        Assert.True(await db.ProposalGenerations.AnyAsync(g => g.Id == first.GenerationId && g.AnswersApproved));
        Assert.True(provider.Prompts.Last().Contains("I completed a similar project", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Generate_IncludesRequiredSkillNamesInProviderPrompt()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "test@test.com", PasswordHash = "x" });
        db.Opportunities.Add(new Opportunity { Id = 1, Title = "Test", Description = "Test project", IsActive = true, BudgetType = OpportunityBudgetType.Fixed });
        db.Skills.AddRange(
            new Skill { Id = 1, Name = "React Native", NormalizedName = "react native" },
            new Skill { Id = 2, Name = "Optional skill", NormalizedName = "optional skill" });
        db.OpportunitySkills.AddRange(
            new OpportunitySkill { OpportunityId = 1, SkillId = 1, IsRequired = true },
            new OpportunitySkill { OpportunityId = 1, SkillId = 2, IsRequired = false });
        await db.SaveChangesAsync();

        provider.EnqueueJson("proposals");
        var generated = await service.GenerateAsync(userId,
            new ProposalGenerateRequest(1, null, null, null, null), CancellationToken.None);

        Assert.NotNull(generated);
        Assert.Contains("React Native", provider.Prompts.Single());
        Assert.DoesNotContain("Optional skill", provider.Prompts.Single());
    }

    [Fact]
    public async Task Generate_WithNoRequiredSkillsStillProducesProposals()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "test@test.com", PasswordHash = "x" });
        db.Opportunities.Add(new Opportunity { Id = 1, Title = "Test", Description = "Test project", IsActive = true, BudgetType = OpportunityBudgetType.Fixed });
        await db.SaveChangesAsync();

        provider.EnqueueJson("proposals");
        var generated = await service.GenerateAsync(userId,
            new ProposalGenerateRequest(1, null, null, null, null), CancellationToken.None);

        Assert.NotNull(generated);
        Assert.Equal(3, generated.Proposals.Count);
        Assert.Contains("\"RequiredSkills\":[]", provider.Prompts.Single());
    }

    [Fact]
    public async Task Edit_PreservesGeneratedOriginal()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "test@test.com", PasswordHash = "x" });
        db.Opportunities.Add(new Opportunity { Id = 1, Title = "Test", Description = "Test project", IsActive = true, BudgetType = OpportunityBudgetType.Fixed });
        await db.SaveChangesAsync();

        provider.EnqueueJson("proposals");
        var generated = await service.GenerateAsync(userId, new ProposalGenerateRequest(1, null, null, null, null), CancellationToken.None);
        var original = generated!.Proposals[0];

        var edited = await service.UpdateAsync(userId, original.Id,
            new UpdateProposalRequest("My edited proposal"), CancellationToken.None);

        Assert.NotNull(edited);
        Assert.True(edited.IsEdited);
        Assert.True((await db.Proposals.FindAsync(original.Id))!.Status == ProposalStatus.Superseded);
    }

    [Fact]
    public async Task Regeneration_IncrementsPerStyleVersions()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "test@test.com", PasswordHash = "x" });
        db.Opportunities.Add(new Opportunity { Id = 1, Title = "Test", Description = "Test project", IsActive = true, BudgetType = OpportunityBudgetType.Fixed });
        await db.SaveChangesAsync();

        provider.EnqueueJson("proposals");
        var first = await service.GenerateAsync(userId, new ProposalGenerateRequest(1, null, null, null, null), CancellationToken.None);
        provider.EnqueueJson("proposals");
        var second = await service.RegenerateAsync(userId, first!.Proposals[0].Id,
            new RegenerateProposalRequest(null), CancellationToken.None);

        Assert.NotNull(second);
        Assert.All(second, p => Assert.Equal(2, p.Version));
    }

    [Fact]
    public async Task SubmittedSnapshot_RemainsUnchangedAfterProposalEdit()
    {
        var (db, service, provider) = await CreateAsync();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Email = "test@test.com", PasswordHash = "x" });
        db.Opportunities.Add(new Opportunity { Id = 1, Title = "Test", Description = "Test project", IsActive = true, BudgetType = OpportunityBudgetType.Fixed });
        await db.SaveChangesAsync();

        provider.EnqueueJson("proposals");
        var generated = await service.GenerateAsync(userId, new ProposalGenerateRequest(1, null, null, null, null), CancellationToken.None);
        var originalText = generated!.Proposals[0].Content;

        var application = new Application
        {
            UserId = userId,
            OpportunityId = 1,
            ProjectTitleSnapshot = "Test",
            SubmittedProposalSnapshot = originalText,
            SourceType = ApplicationSourceType.SubmittedThroughFreelanceRadar,
            Status = ApplicationStatus.UnderReview
        };
        db.Applications.Add(application);
        await db.SaveChangesAsync();

        await service.UpdateAsync(userId, generated.Proposals[0].Id,
            new UpdateProposalRequest("Later edited content"), CancellationToken.None);

        Assert.Equal(originalText, (await db.Applications.FindAsync(application.Id))!.SubmittedProposalSnapshot);
    }

    [Fact]
    public async Task NotConfigured_WritesNothing()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite("Data Source=:memory:").Options;
        var db = new AppDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync(CreateMinimalSchema);
        db.Users.Add(new User { Id = Guid.NewGuid(), Email = "test@test.com", PasswordHash = "x" });
        db.Opportunities.Add(new Opportunity { Id = 1, Title = "Test", Description = "Test project", IsActive = true, BudgetType = OpportunityBudgetType.Fixed });
        await db.SaveChangesAsync();

        var unavailable = new UnavailableAiProvider(Options.Create(new AiProviderOptions { Enabled = false }));
        var service = new ProposalService(db, new TestContext(), unavailable);

        await Assert.ThrowsAsync<ProposalProviderException>(() => service.GenerateAsync(db.Users.Single().Id,
            new ProposalGenerateRequest(1, null, null, null, null), CancellationToken.None));
        Assert.DoesNotContain(await db.ProposalGenerations.ToListAsync(), _ => true);
        Assert.DoesNotContain(await db.Proposals.ToListAsync(), _ => true);
    }
}
