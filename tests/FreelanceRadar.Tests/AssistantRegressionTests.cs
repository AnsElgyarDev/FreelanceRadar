using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using FreelanceRadar.Services.Ai;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class AssistantRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    private const string Url = "/api/assistant/conversations";

    [Fact]
    public async Task Assistant_EndpointsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        var responses = new[]
        {
            await client.PostAsJsonAsync(Url, new { title = "Chat" }),
            await client.GetAsync(Url),
            await client.GetAsync($"{Url}/1/messages"),
            await client.PostAsJsonAsync($"{Url}/1/messages", MessageRequest()),
            await client.DeleteAsync($"{Url}/1")
        };
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }

    [Fact]
    public async Task Assistant_CreateListAndSendReturnsStoredConversationAndMessageContract()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success("A fake assistant response."));
        var alice = await factory.RegisterAndLoginAsync("alice");
        await factory.WithDbAsync(async db =>
        {
            var profile = await db.FreelancerProfiles.SingleAsync(p => p.UserId == alice.Id);
            profile.FullName = "Alice Regression";
            profile.Headline = "Alice Developer";
            profile.Bio = "ALICE_CONFIRMED_CONTEXT";
            profile.Country = "Egypt";
            await db.SaveChangesAsync();
        });
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var create = await client.PostAsJsonAsync(Url, new { title = "  Project guidance  " });
        var conversation = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = conversation.GetProperty("id").GetInt32();
        var sent = await client.PostAsJsonAsync($"{Url}/{id}/messages", MessageRequest("Can I deliver this API?", 1));
        var message = await sent.Content.ReadFromJsonAsync<JsonElement>();
        var messagesResponse = await client.GetAsync($"{Url}/{id}/messages?page=1&pageSize=2");
        var messages = await messagesResponse.Content.ReadFromJsonAsync<JsonElement>();
        var list = await client.GetFromJsonAsync<JsonElement>(Url);
        var prompt = Assert.Single(factory.AiProvider.Requests).Prompt;

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal("Project guidance", conversation.GetProperty("title").GetString());
        Assert.True(conversation.TryGetProperty("createdAt", out _));
        Assert.True(conversation.TryGetProperty("updatedAt", out _));
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        Assert.Equal("Assistant", message.GetProperty("role").GetString());
        Assert.Equal("A fake assistant response.", message.GetProperty("content").GetString());
        Assert.Equal(1, message.GetProperty("relatedOpportunityId").GetInt32());
        Assert.Equal(HttpStatusCode.OK, messagesResponse.StatusCode);
        Assert.Equal(2, messages.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, messages.GetProperty("items").GetArrayLength());
        Assert.Equal("User", messages.GetProperty("items")[0].GetProperty("role").GetString());
        Assert.Equal("Assistant", messages.GetProperty("items")[1].GetProperty("role").GetString());
        Assert.Equal(1, list.GetProperty("totalCount").GetInt32());
        Assert.Contains("ALICE_CONFIRMED_CONTEXT", prompt);
        Assert.Contains("Build ASP.NET Core API", prompt);
    }

    [Fact]
    public async Task Assistant_ConversationAndMessageListsArePaginatedAndOwnedByCaller()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var aliceOne = await aliceClient.PostAsJsonAsync(Url, new { title = "Alice one" });
        var aliceTwo = await aliceClient.PostAsJsonAsync(Url, new { title = "Alice two" });
        var bobConversation = await bobClient.PostAsJsonAsync(Url, new { title = "Bob private" });
        var aliceBody = await aliceOne.Content.ReadFromJsonAsync<JsonElement>();
        var aliceId = aliceBody.GetProperty("id").GetInt32();
        var bobBody = await bobConversation.Content.ReadFromJsonAsync<JsonElement>();
        var bobId = bobBody.GetProperty("id").GetInt32();
        factory.AiProvider.Enqueue(AiProviderResult.Success("First reply."));
        factory.AiProvider.Enqueue(AiProviderResult.Success("Second reply."));
        await aliceClient.PostAsJsonAsync($"{Url}/{aliceId}/messages", MessageRequest("First message"));
        await aliceClient.PostAsJsonAsync($"{Url}/{aliceId}/messages", MessageRequest("Second message"));

        var aliceList = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}?page=1&pageSize=1");
        var aliceMessagesFirst = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}/{aliceId}/messages?page=1&pageSize=2");
        var aliceMessagesSecond = await aliceClient.GetFromJsonAsync<JsonElement>($"{Url}/{aliceId}/messages?page=2&pageSize=2");
        var bobList = await bobClient.GetFromJsonAsync<JsonElement>(Url);
        var foreignMessages = await bobClient.GetAsync($"{Url}/{aliceId}/messages");
        var foreignSend = await bobClient.PostAsJsonAsync($"{Url}/{aliceId}/messages", MessageRequest("Not mine"));
        var aliceCanStillReadBob = await aliceClient.GetAsync($"{Url}/{bobId}/messages");

        Assert.Equal(2, aliceList.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, aliceList.GetProperty("items").GetArrayLength());
        Assert.Equal(2, aliceList.GetProperty("totalPages").GetInt32());
        Assert.Equal(4, aliceMessagesFirst.GetProperty("totalCount").GetInt32());
        Assert.True(aliceMessagesFirst.GetProperty("hasNextPage").GetBoolean());
        Assert.True(aliceMessagesSecond.GetProperty("hasPreviousPage").GetBoolean());
        Assert.Equal(2, aliceMessagesSecond.GetProperty("items").GetArrayLength());
        Assert.Equal(1, bobList.GetProperty("totalCount").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, foreignMessages.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignSend.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, aliceCanStillReadBob.StatusCode);
    }

    [Fact]
    public async Task Assistant_ValidatesConversationTitleMessageAndPagination()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var longTitle = await client.PostAsJsonAsync(Url, new { title = new string('t', 201) });
        var titleBody = await longTitle.Content.ReadFromJsonAsync<JsonElement>();
        var created = await client.PostAsJsonAsync(Url, new { });
        var conversation = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = conversation.GetProperty("id").GetInt32();
        var empty = await client.PostAsJsonAsync($"{Url}/{id}/messages", new { content = "  " });
        var emptyBody = await empty.Content.ReadFromJsonAsync<JsonElement>();
        var tooLong = await client.PostAsJsonAsync($"{Url}/{id}/messages", new { content = new string('x', 4001) });
        var longBody = await tooLong.Content.ReadFromJsonAsync<JsonElement>();
        var invalidPage = await client.GetAsync($"{Url}/{id}/messages?page=0");
        var pageBody = await invalidPage.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, longTitle.StatusCode);
        Assert.True(titleBody.GetProperty("errors").TryGetProperty("title", out _));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("New Conversation", conversation.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.True(emptyBody.GetProperty("errors").TryGetProperty("content", out _));
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.True(longBody.GetProperty("errors").TryGetProperty("content", out _));
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
        Assert.True(pageBody.GetProperty("errors").TryGetProperty("page", out _));
    }

    [Fact]
    public async Task Assistant_UnknownConversationOpportunityAndProposalReturnNotFound()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var get = await client.GetAsync($"{Url}/99999/messages");
        var delete = await client.DeleteAsync($"{Url}/99999");
        var unknownOpportunity = await client.PostAsJsonAsync($"{Url}/1/messages", MessageRequest("Question", 99999));
        var unknownProposal = await client.PostAsJsonAsync($"{Url}/1/messages", new
        {
            content = "Question",
            opportunityId = (int?)null,
            proposalId = 99999
        });

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownOpportunity.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownProposal.StatusCode);
    }

    [Fact]
    public async Task Assistant_ProviderFailureReturnsExplicitProblemAndDoesNotSaveEitherMessage()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Failed(AiProviderFailure.ProviderUnavailable));
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var create = await client.PostAsJsonAsync(Url, new { title = "Failure case" });
        var conversation = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = conversation.GetProperty("id").GetInt32();

        var response = await client.PostAsJsonAsync($"{Url}/{id}/messages", MessageRequest("No fabricated response"));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var messageCount = await factory.WithDbAsync(db => db.AssistantMessages
            .CountAsync(message => message.ConversationId == id));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("AI provider request failed.", body.GetProperty("title").GetString());
        Assert.Equal("ProviderUnavailable", body.GetProperty("providerStatus").GetString());
        Assert.Equal(0, messageCount);
    }

    [Theory]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=101", "pageSize")]
    public async Task Assistant_InvalidConversationPaginationReturnsFieldErrors(string query, string field)
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);

        var response = await client.GetAsync($"{Url}{query}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Assistant_DeleteRemovesOwnedConversationAndMessages()
    {
        factory.AiProvider.Clear();
        factory.AiProvider.Enqueue(AiProviderResult.Success("Response"));
        var alice = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(alice.AccessToken!);
        var create = await client.PostAsJsonAsync(Url, new { title = "Delete me" });
        var body = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetInt32();
        await client.PostAsJsonAsync($"{Url}/{id}/messages", MessageRequest("A message"));

        var delete = await client.DeleteAsync($"{Url}/{id}");
        var messages = await client.GetAsync($"{Url}/{id}/messages");
        var conversations = await client.GetFromJsonAsync<JsonElement>(Url);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, messages.StatusCode);
        Assert.Equal(0, conversations.GetProperty("totalCount").GetInt32());
    }

    private static object MessageRequest(string content = "Please advise.", int? opportunityId = null) => new
    {
        content,
        opportunityId,
        proposalId = (int?)null
    };
}
