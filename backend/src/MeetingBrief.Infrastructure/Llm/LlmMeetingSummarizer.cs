using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MeetingBrief.Application.Abstractions;
using MeetingBrief.Application.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MeetingBrief.Infrastructure.Llm;

/// <summary>
/// Talks to DeepSeek / OpenAI (OpenAI-compatible Chat Completions API) or
/// Anthropic (Messages API) over plain HTTP and turns the answer into a
/// structured draft. No provider SDK is needed, which keeps the adapter small
/// and makes switching providers a configuration change.
/// </summary>
public sealed class LlmMeetingSummarizer(
    HttpClient httpClient,
    IOptions<LlmOptions> options,
    ILogger<LlmMeetingSummarizer> logger) : IMeetingSummarizer
{
    private readonly LlmOptions _options = options.Value;

    public async Task<MeetingSummaryDraft> SummarizeAsync(string transcript, CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        try
        {
            using var request = BuildRequest(transcript);
            using var response = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutCts.Token);

            var responseBody = await response.Content.ReadAsStringAsync(timeoutCts.Token);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "LLM provider {Provider} returned HTTP {StatusCode}: {ResponseBody}",
                    _options.NormalizedProvider,
                    (int)response.StatusCode,
                    Truncate(responseBody, 600));

                throw new MeetingSummarizationException(
                    MeetingSummarizationException.UnavailableCode,
                    $"Языковая модель вернула ошибку HTTP {(int)response.StatusCode}.");
            }

            var (content, responseModel) = ReadProviderResponse(responseBody);
            return LlmResponseParser.Parse(content, responseModel ?? _options.ResolveModel());
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "LLM request timed out after {TimeoutSeconds} seconds", _options.TimeoutSeconds);
            throw new MeetingSummarizationException(
                MeetingSummarizationException.TimeoutCode,
                "Языковая модель не ответила вовремя.",
                exception);
        }
        catch (MeetingSummarizationException)
        {
            throw;
        }
        catch (LlmResponseParseException exception)
        {
            logger.LogWarning(exception, "LLM returned an unparseable response");
            throw new MeetingSummarizationException(
                MeetingSummarizationException.InvalidResponseCode,
                "Ответ языковой модели не удалось разобрать.",
                exception);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "LLM returned malformed JSON at the transport level");
            throw new MeetingSummarizationException(
                MeetingSummarizationException.InvalidResponseCode,
                "Ответ языковой модели не удалось разобрать.",
                exception);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Could not reach LLM provider");
            throw new MeetingSummarizationException(
                MeetingSummarizationException.UnavailableCode,
                "Не удалось подключиться к языковой модели.",
                exception);
        }
    }

    private HttpRequestMessage BuildRequest(string transcript)
    {
        var userPrompt = MeetingPrompt.BuildUserPrompt(transcript);

        if (_options.NormalizedProvider == "anthropic")
        {
            var payload = new Dictionary<string, object?>
            {
                ["model"] = _options.ResolveModel(),
                ["max_tokens"] = _options.MaxOutputTokens,
                ["temperature"] = 0.1,
                ["system"] = MeetingPrompt.System,
                ["messages"] = new[] { new { role = "user", content = userPrompt } }
            };

            var request = new HttpRequestMessage(HttpMethod.Post, _options.ResolveEndpoint())
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.TryAddWithoutValidation("x-api-key", _options.ApiKey);
            request.Headers.TryAddWithoutValidation("anthropic-version", _options.AnthropicVersion);
            return request;
        }

        var chatPayload = new Dictionary<string, object?>
        {
            ["model"] = _options.ResolveModel(),
            ["messages"] = new object[]
            {
                new { role = "system", content = MeetingPrompt.System },
                new { role = "user", content = userPrompt }
            },
            ["temperature"] = 0.1,
            ["max_tokens"] = _options.MaxOutputTokens,
            ["response_format"] = new { type = "json_object" },
            ["stream"] = false
        };

        var chatRequest = new HttpRequestMessage(HttpMethod.Post, _options.ResolveEndpoint())
        {
            Content = JsonContent.Create(chatPayload)
        };
        chatRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        return chatRequest;
    }

    private static (string Content, string? Model) ReadProviderResponse(string responseBody)
    {
        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;

        if (root.TryGetProperty("choices", out var choices)
            && choices.ValueKind == JsonValueKind.Array
            && choices.GetArrayLength() > 0)
        {
            var choice = choices[0];
            if (!choice.TryGetProperty("message", out var message)
                || !message.TryGetProperty("content", out var contentElement))
            {
                throw new LlmResponseParseException("В ответе модели нет сообщения.");
            }

            var content = contentElement.ValueKind switch
            {
                JsonValueKind.String => contentElement.GetString() ?? string.Empty,
                JsonValueKind.Array => string.Concat(contentElement.EnumerateArray()
                    .Where(part => part.ValueKind == JsonValueKind.Object
                        && part.TryGetProperty("text", out _))
                    .Select(part => part.GetProperty("text").GetString())),
                _ => string.Empty
            };

            var model = root.TryGetProperty("model", out var modelElement) && modelElement.ValueKind == JsonValueKind.String
                ? modelElement.GetString()
                : null;

            return (content, model);
        }

        if (root.TryGetProperty("content", out var anthropicContent)
            && anthropicContent.ValueKind == JsonValueKind.Array)
        {
            var text = string.Concat(anthropicContent.EnumerateArray()
                .Where(block => block.ValueKind == JsonValueKind.Object
                    && block.TryGetProperty("type", out var type)
                    && type.GetString() == "text"
                    && block.TryGetProperty("text", out _))
                .Select(block => block.GetProperty("text").GetString()));

            var model = root.TryGetProperty("model", out var modelElement) && modelElement.ValueKind == JsonValueKind.String
                ? modelElement.GetString()
                : null;

            return (text, model);
        }

        throw new LlmResponseParseException("Неизвестный формат ответа языковой модели.");
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength] + "…";
    }
}
