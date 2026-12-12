using System.Net;
using System.Text.Json;
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using StorySpoilTests.DTOs;

namespace StorySpoilTests.Tests;

[TestFixture]
[NonParallelizable]
public class StoryApiTests
{
    private const string BaseUrl = "http://144.91.123.158:100/api";
    private static RestClient? client;
    private static string? storyId;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [OneTimeSetUp]
    public async Task Authenticate()
    {
        var userName = Environment.GetEnvironmentVariable("STORY_USERNAME");
        var password = Environment.GetEnvironmentVariable("STORY_PASSWORD");

        Assert.That(userName, Is.Not.Null.And.Not.Empty,
            "Set the STORY_USERNAME environment variable before running the tests.");
        Assert.That(password, Is.Not.Null.And.Not.Empty,
            "Set the STORY_PASSWORD environment variable before running the tests.");

        var unauthenticatedClient = new RestClient(BaseUrl);
        var loginRequest = new RestRequest("User/Authentication", Method.Post);
        loginRequest.AddJsonBody(new { userName, password });

        var loginResponse = await unauthenticatedClient.ExecuteAsync(loginRequest);
        Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK),
            $"Login failed. HTTP {(int)loginResponse.StatusCode}: {loginResponse.Content}");

        using var document = JsonDocument.Parse(loginResponse.Content ?? "{}");
        var token = FindStringProperty(document.RootElement, "accessToken");
        Assert.That(token, Is.Not.Null.And.Not.Empty,
            "The login response did not contain an accessToken.");

        var options = new RestClientOptions(BaseUrl)
        {
            Authenticator = new JwtAuthenticator(token!)
        };
        client = new RestClient(options);
    }

    [Test, Order(1)]
    public async Task CreateStory_WithRequiredFields_ShouldReturnCreated()
    {
        var request = new RestRequest("Story/Create", Method.Post);
        request.AddJsonBody(new StoryDTO
        {
            Title = $"Exam story {Guid.NewGuid():N}",
            Description = "Story created by the automated RestSharp exam tests.",
            Url = ""
        });

        var response = await client!.ExecuteAsync<ApiResponseDTO>(request);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
                $"Unexpected response: {response.Content}");
            Assert.That(response.Data?.StoryId, Is.Not.Null.And.Not.Empty,
                "The response did not contain StoryId.");
            Assert.That(response.Data?.Msg, Is.EqualTo("Successfully created!"));
        });

        storyId = response.Data!.StoryId;
    }

    [Test, Order(2)]
    public async Task EditCreatedStory_ShouldReturnOk()
    {
        Assert.That(storyId, Is.Not.Null.And.Not.Empty, "Create test must run first.");

        var request = new RestRequest($"Story/Edit/{Uri.EscapeDataString(storyId!)}", Method.Put);
        request.AddJsonBody(new StoryDTO
        {
            Title = $"Edited exam story {Guid.NewGuid():N}",
            Description = "Updated description from the automated exam tests.",
            Url = ""
        });

        var response = await client!.ExecuteAsync<ApiResponseDTO>(request);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"Unexpected response: {response.Content}");
            Assert.That(response.Data?.Msg, Does.Contain("Successfully edited"));
        });
    }

    [Test, Order(3)]
    public async Task GetAllStories_ShouldReturnNonEmptyArray()
    {
        var request = new RestRequest("Story/All", Method.Get);
        var response = await client!.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
            $"Unexpected response: {response.Content}");
        Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

        using var document = JsonDocument.Parse(response.Content!);
        Assert.That(document.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Array),
            "The API response should be a JSON array.");
        Assert.That(document.RootElement.GetArrayLength(), Is.GreaterThan(0),
            "The API returned an empty stories array.");
    }

    [Test, Order(4)]
    public async Task DeleteCreatedStory_ShouldReturnOk()
    {
        Assert.That(storyId, Is.Not.Null.And.Not.Empty, "Create test must run first.");

        var request = new RestRequest($"Story/Delete/{Uri.EscapeDataString(storyId!)}", Method.Delete);
        var response = await client!.ExecuteAsync<ApiResponseDTO>(request);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"Unexpected response: {response.Content}");
            Assert.That(response.Data?.Msg, Is.EqualTo("Deleted successfully!"));
        });
    }

    [Test, Order(5)]
    public async Task CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
    {
        var request = new RestRequest("Story/Create", Method.Post);
        request.AddJsonBody(new { title = "", description = "", url = "" });

        var response = await client!.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
            $"Expected 400 Bad Request, received {(int)response.StatusCode}: {response.Content}");
    }

    [Test, Order(6)]
    public async Task EditNonExistingStory_ShouldReturnNotFound()
    {
        var missingId = Guid.NewGuid().ToString();
        var request = new RestRequest($"Story/Edit/{Uri.EscapeDataString(missingId)}", Method.Put);
        request.AddJsonBody(new StoryDTO
        {
            Title = "This story does not exist",
            Description = "Negative test",
            Url = ""
        });

        var response = await client!.ExecuteAsync(request);
        var message = ReadMessage(response.Content);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                $"Unexpected response: {response.Content}");
            Assert.That(message, Does.Contain("No spoilers"));
        });
    }

    [Test, Order(7)]
    public async Task DeleteNonExistingStory_ShouldReturnBadRequest()
    {
        var missingId = Guid.NewGuid().ToString();
        var request = new RestRequest($"Story/Delete/{Uri.EscapeDataString(missingId)}", Method.Delete);
        var response = await client!.ExecuteAsync(request);
        var message = ReadMessage(response.Content);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"Unexpected response: {response.Content}");
            Assert.That(message, Is.EqualTo("Unable to delete this story spoiler!"));
        });
    }

    private static string? ReadMessage(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        try
        {
            using var document = JsonDocument.Parse(content);
            return FindStringProperty(document.RootElement, "msg")
                ?? FindStringProperty(document.RootElement, "message");
        }
        catch (JsonException)
        {
            return content;
        }
    }

    private static string? FindStringProperty(JsonElement element, string propertyName)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return null;

        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase)
                && property.Value.ValueKind == JsonValueKind.String)
                return property.Value.GetString();
        }

        return null;
    }
}
