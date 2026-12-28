using System.Net;
using System.Text;
using System.Text.Json;
using MeetingBrief.Application.Exceptions;
using MeetingBrief.Infrastructure.Llm;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MeetingBrief.Tests;

public sealed class LlmOptionsTests
{
    [Theory]
    [InlineData("deepseek", "deepseek-chat", "https://api.deepseek.com/v1/chat/completions")]
    [InlineData("openai", "gpt-4.1", "https://api.openai.com/v1/chat/completions")]
    [InlineData("anthropic", "claude-sonnet-4-5", "https://api.anthropic.com/v1/messages")]
    public void ResolveDefaults_ForEachProvider(string provider, string expectedModel, string expectedEndpoint)
    {
        var options = new LlmOptions { Provider = provider };

        Assert.Equal(expectedModel, options.ResolveModel());
        Assert.Equal(expectedEndpoint, options.ResolveEndpoint());
    }

    [Fact]
    public void ResolveEndpoint_WithCustomBaseUrl_AppendsOnlyMissingPath()
    {
        Assert.Equal(
            "http://localhost:4010/v1/chat/completions",
            new LlmOptions { Provider = "openai", BaseUrl = "http://localhost:4010/v1/" }.ResolveEndpoint());

        Assert.Equal(
            "https://proxy.example.com/v1/chat/completions",
            new LlmOptions { Provider = "deepseek", BaseUrl = "https://proxy.example.com/v1/chat/completions" }.ResolveEndpoint());

        Assert.Equal(
            "https://proxy.example.com/anthropic/messages",
            new LlmOptions { Provider = "anthropic", BaseUrl = "https://proxy.example.com/anthropic" }.ResolveEndpoint());
    }

    [Fact]
    public void Validate_ReportsMissingKeyAndUnknownProvider()
    {
        var errors = new LlmOptions { Provider = "other", ApiKey = "" }.Validate();

        Assert.Contains(errors, error => error.Contains("Llm__Provider"));
        Assert.Contains(errors, error => error.Contains("Llm__ApiKey"));
    }

    [Fact]
    public void Validate_DefaultDeepSeekWithKey_IsValid()
    {
        var errors = new LlmOptions { ApiKey = "test-key" }.Validate();

        Assert.Empty(errors);
    }
}

public sealed class LlmMeetingSummarizerTests
{
    [Fact]
    public async Task SummarizeAsync_DeepSeek_SendsChatCompletionRequestAndParsesAnswer()
    {
        string? capturedBody = null;
        HttpRequestMessage? capturedRequest = null;
        var handler = new StubHttpMessageHandler(async (request, _) =>
        {
            capturedRequest = request;
            capturedBody = await request.Content!.ReadAsStringAsync();
            return JsonResponse("""
                {
                  "model": "deepseek-chat",
                  "choices": [{
                    "message": {
                      "content": "{\"summary\":\"Договорились выпустить версию в пятницу.\",\"tasks\":[{\"title\":\"Подготовить макет\",\"assignee\":\"Аня\",\"deadline\":null}]}"
                    }
                  }]
                }
                """);
        });

        var summarizer = CreateSummarizer(handler, new LlmOptions { Provider = "deepseek", ApiKey = "secret-key" });
        var draft = await summarizer.SummarizeAsync("Аня подготовит макет.", CancellationToken.None);

        Assert.Equal("Договорились выпустить версию в пятницу.", draft.Summary);
        Assert.Equal("deepseek-chat", draft.Model);
        Assert.Equal("Аня", Assert.Single(draft.Tasks).Assignee);
        Assert.Equal("https://api.deepseek.com/v1/chat/completions", capturedRequest!.RequestUri!.ToString());
        Assert.Equal("Bearer", capturedRequest.Headers.Authorization!.Scheme);
        Assert.Equal("secret-key", capturedRequest.Headers.Authorization.Parameter);

        using var body = JsonDocument.Parse(capturedBody!);
        Assert.Equal("deepseek-chat", body.RootElement.GetProperty("model").GetString());
        Assert.Equal("json_object", body.RootElement.GetProperty("response_format").GetProperty("type").GetString());
        var messages = body.RootElement.GetProperty("messages");
        Assert.Equal(2, messages.GetArrayLength());
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Contains("Аня подготовит макет.", messages[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task SummarizeAsync_Anthropic_SendsMessagesRequestWithAnthropicHeaders()
    {
        HttpRequestMessage? capturedRequest = null;
        string? capturedBody = null;
        var handler = new StubHttpMessageHandler(async (request, _) =>
        {
            capturedRequest = request;
            capturedBody = await request.Content!.ReadAsStringAsync();
            return JsonResponse("""
                {
                  "model": "claude-sonnet-4-5",
                  "content": [{ "type": "text", "text": "{\"summary\":\"Обсудили запуск.\",\"tasks\":[]}" }]
                }
                """);
        });

        var summarizer = CreateSummarizer(handler, new LlmOptions { Provider = "anthropic", ApiKey = "anthropic-key" });
        var draft = await summarizer.SummarizeAsync("Обсудили запуск.", CancellationToken.None);

        Assert.Equal("Обсудили запуск.", draft.Summary);
        Assert.Empty(draft.Tasks);
        Assert.Equal("https://api.anthropic.com/v1/messages", capturedRequest!.RequestUri!.ToString());
        Assert.Equal("anthropic-key", capturedRequest.Headers.GetValues("x-api-key").Single());
        Assert.Equal("2023-06-01", capturedRequest.Headers.GetValues("anthropic-version").Single());

        using var body = JsonDocument.Parse(capturedBody!);
        Assert.Equal("claude-sonnet-4-5", body.RootElement.GetProperty("model").GetString());
        var userMessage = body.RootElement.GetProperty("messages")[0];
        Assert.Equal("user", userMessage.GetProperty("role").GetString());
        Assert.Contains("Обсудили запуск.", userMessage.GetProperty("content").GetString());
    }

    [Fact]
    public async Task SummarizeAsync_WhenProviderReturnsError_ThrowsUnavailable()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent("""{"error":"invalid api key"}""", Encoding.UTF8, "application/json")
            }));
        var summarizer = CreateSummarizer(handler, new LlmOptions { Provider = "deepseek", ApiKey = "bad-key" });

        var exception = await Assert.ThrowsAsync<MeetingSummarizationException>(() =>
            summarizer.SummarizeAsync("Текст", CancellationToken.None));

        Assert.Equal(MeetingSummarizationException.UnavailableCode, exception.Code);
    }

    [Fact]
    public async Task SummarizeAsync_WhenProviderReturnsGarbage_ThrowsInvalidResponse()
    {
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse("""{"choices":[{"message":{"content":"не json"}}]}""" )));
        var summarizer = CreateSummarizer(handler, new LlmOptions { Provider = "deepseek", ApiKey = "key" });

        var exception = await Assert.ThrowsAsync<MeetingSummarizationException>(() =>
            summarizer.SummarizeAsync("Текст", CancellationToken.None));

        Assert.Equal(MeetingSummarizationException.InvalidResponseCode, exception.Code);
    }

    [Fact]
    public async Task SummarizeAsync_WhenProviderIsSlow_ThrowsTimeout()
    {
        var handler = new StubHttpMessageHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
            return JsonResponse("{}");
        });
        var summarizer = CreateSummarizer(handler, new LlmOptions
        {
            Provider = "deepseek",
            ApiKey = "key",
            TimeoutSeconds = 1
        });

        var exception = await Assert.ThrowsAsync<MeetingSummarizationException>(() =>
            summarizer.SummarizeAsync("Текст", CancellationToken.None));

        Assert.Equal(MeetingSummarizationException.TimeoutCode, exception.Code);
    }

    private static LlmMeetingSummarizer CreateSummarizer(HttpMessageHandler handler, LlmOptions options)
    {
        return new LlmMeetingSummarizer(
            new HttpClient(handler),
            Options.Create(options),
            NullLogger<LlmMeetingSummarizer>.Instance);
    }

    private static HttpResponseMessage JsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return handler(request, cancellationToken);
        }
    }
}
