using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SynonymsSearchTool.Api.Core;
using SynonymsSearchTool.Api.Dtos;
using SynonymsSearchTool.Api.Infrastructure;

namespace SynonymsSearchTool.ApiTests;

public class SynonymsApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public SynonymsApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostSynonyms_ReturnsCreated()
    {
        var request = new AddSynonymsRequest
        {
            Word = "clean",
            Synonyms = new[] { "wash", "rinse" }
        };

        var response = await _client.PostAsJsonAsync("/api/synonyms", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task GetSynonyms_DirectAndTransitive_WorkAsExpected()
    {
        await _client.PostAsJsonAsync("/api/synonyms", new AddSynonymsRequest
        {
            Word = "clean",
            Synonyms = new[] { "wash" }
        });

        await _client.PostAsJsonAsync("/api/synonyms", new AddSynonymsRequest
        {
            Word = "wash",
            Synonyms = new[] { "rinse" }
        });

        var directResponse = await _client.GetFromJsonAsync<SynonymsResponse>("/api/synonyms/clean");
        Assert.NotNull(directResponse);
        Assert.Equal("direct", directResponse!.LookupMode);
        Assert.Contains("wash", directResponse.Synonyms);

        var transitiveResponse = await _client.GetFromJsonAsync<SynonymsResponse>("/api/synonyms/clean?transitive=true");
        Assert.NotNull(transitiveResponse);
        Assert.Equal("transitive", transitiveResponse!.LookupMode);
        Assert.Contains("wash", transitiveResponse.Synonyms);
        Assert.Contains("rinse", transitiveResponse.Synonyms);
    }

    [Fact]
    public async Task GetSynonyms_ReturnsNotFoundForUnknownWord()
    {
        var response = await _client.GetAsync("/api/synonyms/unknown");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("not_found", error!.Code);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }

    [Fact]
    public async Task PostSynonyms_ReturnsBadRequestForInvalidInput()
    {
        var request = new AddSynonymsRequest
        {
            Word = "   ",
            Synonyms = new[] { "wash" }
        };

        var response = await _client.PostAsJsonAsync("/api/synonyms", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostSynonyms_ReturnsBadRequestWhenWordContainsInvalidCharacters()
    {
        var request = new AddSynonymsRequest
        {
            Word = "clean!",
            Synonyms = new[] { "wash" }
        };

        var response = await _client.PostAsJsonAsync("/api/synonyms", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }


    [Fact]
    public async Task GetSynonyms_ReturnsEmptyListWhenWordHasNoSynonyms()
    {
        await using var factory = new CustomStoreFactory(new EmptySynonymStore());
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/synonyms/existing");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<SynonymsResponse>();
        Assert.NotNull(body);
        Assert.Empty(body!.Synonyms);
    }

    [Fact]
    public async Task GetSynonyms_ReturnsSynonymsSortedAlphabetically()
    {
        await using var factory = new CustomStoreFactory(new InMemorySynonymStore());
        var client = factory.CreateClient();

        var request = new AddSynonymsRequest
        {
            Word = "clean",
            Synonyms = new[] { "scrub", "wash", "rinse" }
        };

        await client.PostAsJsonAsync("/api/synonyms", request);

        var response = await client.GetFromJsonAsync<SynonymsResponse>("/api/synonyms/clean");

        Assert.NotNull(response);
        var expectedOrder = new[] { "rinse", "scrub", "wash" };
        Assert.Equal(expectedOrder, response!.Synonyms);
    }
}

public sealed class ErrorResponse
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class EmptySynonymStore : ISynonymStore
{
    public void AddSynonyms(string word, IEnumerable<string> synonyms)
    {
    }

    public IReadOnlyCollection<string> GetDirectSynonyms(string word) => Array.Empty<string>();

    public IReadOnlyCollection<string> GetTransitiveSynonyms(string word) => Array.Empty<string>();

    public bool ContainsWord(string word) => string.Equals(word, "existing", StringComparison.OrdinalIgnoreCase);
}

public class CustomStoreFactory : WebApplicationFactory<Program>
{
    private readonly ISynonymStore _store;

    public CustomStoreFactory(ISynonymStore store)
    {
        _store = store;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(ISynonymStore));
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            services.AddSingleton(_store);
        });
    }
}

