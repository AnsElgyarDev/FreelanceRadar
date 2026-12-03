using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using FreelanceRadar.Services.Ai;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class ProposalRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/proposals";

    [Fact]
    public async Task Proposals_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        var responses = new[]
        {
            await client.PostAsJsonAsync($"{Url}/generate", GenerateRequest()),
            await client.GetAsync($"{Url}/1"),
            await client.GetAsync($"{Url}/1/versions"),
            await client.PutAsJsonAsync($"{Url}/1", new { content = "Edited" }),
            await client.PostAsJsonAsync($"{Url}/1/regenerate", new { additionalInstructions = "Rewrite" }),
            await client.PostAsync($"{Url}/1/save", null)
        };
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }

    [Fact]
    public async Task Proposals_GenerateReturnsThreeDistinctStylesAndUsesConfirmedOwnedContext()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success(ProposalsJson()));
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        await factory.WithDbAsync(async db =>
        {
            var profiles = await db.FreelancerProfiles
                .Where(profile => profile.UserId == alice.Id || profile.UserId == bob.Id)
                .ToListAsync();
            var aliceProfile = profiles.Single(profile => profile.UserId == alice.Id);
            aliceProfile.FullName = "Alice Regression";
            aliceProfile.Headline = "Alice Backend Expert";
            aliceProfile.Bio = "ALICE_CONFIRMED_SUMMARY";
            aliceProfile.Country = "Egypt";
            var bobProfile = profiles.Single(profile => profile.UserId == bob.Id);
            bobProfile.FullName = "Bob Regression";
            bobProfile.Headline = "Bob Private Headline";
            bobProfile.Bio = "BOB_PRIVATE_SUMMARY";
            bobProfile.Country = "Egypt";
            await db.SaveChangesAsync();
        });
        var opportunityId = await CreateOpportunityAsync();
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync($"{Url}/generate", GenerateRequest(opportunityId, "Keep it concise."));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var proposals = body.GetProperty("proposals").EnumerateArray().ToArray();
        var prompt = Assert.Single(factory.AiProvider.Requests).Prompt;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Completed", body.GetProperty("status").GetString());
        Assert.Empty(body.GetProperty("questions").EnumerateArray());
        Assert.Equal(3, proposals.Length);
        Assert.Equal(
            new[] { "CreativePersuasive", "DetailedProfessional", "ShortDirect" },
            proposals.Select(proposal => proposal.GetProperty("style").GetString()).OrderBy(style => style).ToArray());
        Assert.Equal(3, proposals.Select(proposal => proposal.GetProperty("content").GetString()).Distinct().Count());
        Assert.All(proposals, proposal =>
        {
            Assert.True(proposal.GetProperty("generationId").GetInt32() > 0);
            Assert.Equal(1, proposal.GetProperty("version").GetInt32());
            Assert.Equal("Draft", proposal.GetProperty("status").GetString());
            Assert.False(proposal.GetProperty("isEdited").GetBoolean());
            Assert.True(proposal.TryGetProperty("createdAt", out _));
            Assert.True(proposal.TryGetProperty("updatedAt", out _));
        });
        Assert.Contains("ALICE_CONFIRMED_SUMMARY", prompt);
        Assert.DoesNotContain("BOB_PRIVATE_SUMMARY", prompt);
        Assert.DoesNotContain(alice.Email, prompt);
        Assert.Contains("Keep it concise.", prompt);
        Assert.Contains("Do not invent experience", prompt);
    }

    [Fact]
    public async Task Proposals_MissingEssentialInformationReturnsQuestionsWithoutProposalRows()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success(QuestionsJson()));
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync($"{Url}/generate", GenerateRequest());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("AwaitingAnswers", body.GetProperty("status").GetString());
        Assert.InRange(body.GetProperty("questions").GetArrayLength(), 4, 5);
        Assert.Empty(body.GetProperty("proposals").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("pendingAnswers").ValueKind);
        Assert.All(body.GetProperty("questions").EnumerateArray(), question =>
        {
            Assert.False(string.IsNullOrWhiteSpace(question.GetProperty("question").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(question.GetProperty("key").GetString()));
        });
    }

    [Fact]
    public async Task Proposals_EditVersionsRegenerateAndSavePreserveEveryVersion()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success(ProposalsJson()));
        factory.AiProvider.Enqueue(AiProviderResult.Success(ProposalsJson("Regenerated")));
        var alice = await factory.RegisterAndLoginAsync("alice");
        var opportunityId = await CreateOpportunityAsync();
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var generated = await client.PostAsJsonAsync($"{Url}/generate", GenerateRequest(opportunityId));
        var generatedBody = await generated.Content.ReadFromJsonAsync<JsonElement>();
        var first = generatedBody.GetProperty("proposals")[0];
        var proposalId = first.GetProperty("id").GetInt32();

        var edit = await client.PutAsJsonAsync($"{Url}/{proposalId}", new { content = "User-edited proposal." });
        var editBody = await edit.Content.ReadFromJsonAsync<JsonElement>();
        var versions = await client.GetAsync($"{Url}/{proposalId}/versions");
        var versionBody = await versions.Content.ReadFromJsonAsync<JsonElement>();
        var regenerate = await client.PostAsJsonAsync($"{Url}/{proposalId}/regenerate", new { additionalInstructions = "Regenerated" });
        var regenerated = await regenerate.Content.ReadFromJsonAsync<JsonElement>();
        var save = await client.PostAsync($"{Url}/{editBody.GetProperty("id").GetInt32()}/save", null);
        var saved = await save.Content.ReadFromJsonAsync<JsonElement>();
        var get = await client.GetFromJsonAsync<JsonElement>($"{Url}/{saved.GetProperty("id").GetInt32()}");

        Assert.Equal(HttpStatusCode.OK, generated.StatusCode);
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        Assert.Equal("User-edited proposal.", editBody.GetProperty("content").GetString());
        Assert.True(editBody.GetProperty("isEdited").GetBoolean());
        Assert.Equal(2, editBody.GetProperty("version").GetInt32());
        Assert.Equal("Superseded", (await client.GetFromJsonAsync<JsonElement>($"{Url}/{proposalId}"))
            .GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.OK, versions.StatusCode);
        Assert.Equal(2, versionBody.GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, regenerate.StatusCode);
        Assert.Equal(3, regenerated.GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        Assert.Equal("Saved", saved.GetProperty("status").GetString());
        Assert.Equal("Saved", get.GetProperty("status").GetString());
        Assert.Equal("User-edited proposal.", get.GetProperty("content").GetString());
    }

    [Fact]
    public async Task Proposals_AnswerFlowRequiresApprovalBeforeGeneration()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success(QuestionsJson()));
        factory.AiProvider.Enqueue(AiProviderResult.Success(ProposalsJson()));
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var initial = await client.PostAsJsonAsync($"{Url}/generate", GenerateRequest());
        var initialBody = await initial.Content.ReadFromJsonAsync<JsonElement>();
        var generationId = initialBody.GetProperty("generationId").GetInt32();
        var answer = await client.PostAsJsonAsync($"{Url}/generate", new
        {
            generationId,
            answers = new Dictionary<string, string> { ["experience"] = "I built APIs with ASP.NET Core." },
            approveAnswers = false
        });
        var pending = await answer.Content.ReadFromJsonAsync<JsonElement>();
        var approved = await client.PostAsJsonAsync($"{Url}/generate", new
        {
            generationId,
            approveAnswers = true
        });
        var completed = await approved.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, initial.StatusCode);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal("AwaitingApproval", pending.GetProperty("status").GetString());
        Assert.Equal("I built APIs with ASP.NET Core.", pending.GetProperty("pendingAnswers").GetProperty("experience").GetString());
        Assert.Empty(pending.GetProperty("proposals").EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        Assert.Equal("Completed", completed.GetProperty("status").GetString());
        Assert.Equal(3, completed.GetProperty("proposals").GetArrayLength());
    }

    [Fact]
    public async Task Proposals_ValidationUnknownResourcesAndForeignOwnershipUseSpecErrors()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);

        var missingOpportunity = await aliceClient.PostAsJsonAsync($"{Url}/generate", GenerateRequest(99999));
        var invalidRequest = await aliceClient.PostAsJsonAsync($"{Url}/generate", new { });
        var invalidBody = await invalidRequest.Content.ReadFromJsonAsync<JsonElement>();
        var opportunityId = await CreateOpportunityAsync();
        factory.AiProvider.Enqueue(AiProviderResult.Success(ProposalsJson()));
        var created = await aliceClient.PostAsJsonAsync($"{Url}/generate", GenerateRequest(opportunityId));
        var createdBody = await created.Content.ReadFromJsonAsync<JsonElement>();
        var proposalId = createdBody.GetProperty("proposals")[0].GetProperty("id").GetInt32();
        var foreignGet = await bobClient.GetAsync($"{Url}/{proposalId}");
        var foreignUpdate = await bobClient.PutAsJsonAsync($"{Url}/{proposalId}", new { content = "Not mine" });
        var foreignSave = await bobClient.PostAsync($"{Url}/{proposalId}/save", null);
        var foreignRegenerate = await bobClient.PostAsJsonAsync($"{Url}/{proposalId}/regenerate", new { });

        Assert.Equal(HttpStatusCode.NotFound, missingOpportunity.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidRequest.StatusCode);
        Assert.True(invalidBody.GetProperty("errors").TryGetProperty("opportunityId", out _));
        Assert.Equal(HttpStatusCode.NotFound, foreignGet.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignSave.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignRegenerate.StatusCode);
    }

    [Theory]
    [InlineData(AiProviderFailure.ProviderTimeout, HttpStatusCode.GatewayTimeout)]
    [InlineData(AiProviderFailure.ProviderUnavailable, HttpStatusCode.ServiceUnavailable)]
    [InlineData(AiProviderFailure.NotConfigured, HttpStatusCode.ServiceUnavailable)]
    [InlineData(AiProviderFailure.RateLimited, HttpStatusCode.TooManyRequests)]
    [InlineData(AiProviderFailure.TokenOrUsageLimit, HttpStatusCode.TooManyRequests)]
    [InlineData(AiProviderFailure.InvalidResponse, HttpStatusCode.BadGateway)]
    [InlineData(AiProviderFailure.ProviderRejectedRequest, HttpStatusCode.BadGateway)]
    public async Task Proposals_ProviderFailuresReturnExplicitProblemStatus(AiProviderFailure failure, HttpStatusCode expected)
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Failed(failure));
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync($"{Url}/generate", GenerateRequest());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("AI provider request failed.", body.GetProperty("title").GetString());
        Assert.Equal(failure.ToString(), body.GetProperty("providerStatus").GetString());
    }

    [Fact]
    public async Task Proposals_InvalidProviderOutputIsRejectedAndNeverStored()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success("""{"mode":"proposals","proposals":[{"style":"ShortDirect","content":"Only one"}]}"""));
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.PostAsJsonAsync($"{Url}/generate", GenerateRequest());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var stored = await factory.WithDbAsync(db => db.Proposals.CountAsync(p => p.UserId == alice.Id));

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("InvalidResponse", body.GetProperty("providerStatus").GetString());
        Assert.Equal(0, stored);
    }

    private static object GenerateRequest(int opportunityId = 1, string? additionalInstructions = null) => new
    {
        opportunityId,
        generationId = (int?)null,
        answers = (Dictionary<string, string>?)null,
        approveAnswers = (bool?)null,
        additionalInstructions
    };

    private static string ProposalsJson(string prefix = "") => $$"""
        {
          "mode": "proposals",
          "questions": [],
          "proposals": [
            {"style":"ShortDirect","content":"{{prefix}}Short and direct proposal."},
            {"style":"CreativePersuasive","content":"{{prefix}}Creative persuasive proposal."},
            {"style":"DetailedProfessional","content":"{{prefix}}Detailed professional proposal."}
          ]
        }
        """;

    private static string QuestionsJson() => """
        {
          "mode": "questions",
          "questions": [
            {"key":"similarWork","question":"Have you completed similar work?"},
            {"key":"approach","question":"How would you approach this project?"},
            {"key":"timeline","question":"What timeline can you support?"},
            {"key":"technology","question":"Which required technology have you used?"}
          ],
          "proposals": []
        }
        """;

    private async Task<int> CreateOpportunityAsync() =>
        await factory.WithDbAsync(async db =>
        {
            var opportunity = new Opportunity
            {
                Title = $"Proposal test opportunity {Guid.NewGuid():N}",
                Description = "A sufficiently detailed opportunity to test safe proposal generation and the exact style contract.",
                BudgetType = OpportunityBudgetType.Fixed,
                BudgetMin = 100,
                BudgetMax = 500,
                Currency = "USD",
                SourceType = OpportunitySourceType.Demo,
                DataStatus = OpportunityDataStatus.Available,
                IsActive = true
            };
            db.Opportunities.Add(opportunity);
            await db.SaveChangesAsync();
            return opportunity.Id;
        });
}
