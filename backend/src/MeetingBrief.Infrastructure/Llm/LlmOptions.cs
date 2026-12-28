using Microsoft.Extensions.Options;

namespace MeetingBrief.Infrastructure.Llm;

public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public string Provider { get; set; } = "deepseek";
    public string? ApiKey { get; set; }
    public string? Model { get; set; }
    public string? BaseUrl { get; set; }
    public int TimeoutSeconds { get; set; } = 60;
    public int MaxOutputTokens { get; set; } = 1800;
    public string AnthropicVersion { get; set; } = "2023-06-01";

    public string NormalizedProvider => (Provider ?? string.Empty).Trim().ToLowerInvariant();

    public string ResolveModel()
    {
        if (!string.IsNullOrWhiteSpace(Model))
        {
            return Model.Trim();
        }

        return NormalizedProvider switch
        {
            "openai" => "gpt-4.1",
            "anthropic" => "claude-sonnet-4-5",
            _ => "deepseek-chat"
        };
    }

    public string ResolveEndpoint()
    {
        var customBaseUrl = BaseUrl?.Trim().TrimEnd('/');

        if (NormalizedProvider == "anthropic")
        {
            var baseUrl = string.IsNullOrWhiteSpace(customBaseUrl)
                ? "https://api.anthropic.com/v1"
                : customBaseUrl;

            return baseUrl.EndsWith("/messages", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : $"{baseUrl}/messages";
        }

        var defaultBaseUrl = NormalizedProvider == "openai"
            ? "https://api.openai.com/v1"
            : "https://api.deepseek.com/v1";

        var resolvedBaseUrl = string.IsNullOrWhiteSpace(customBaseUrl) ? defaultBaseUrl : customBaseUrl;

        return resolvedBaseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
            ? resolvedBaseUrl
            : $"{resolvedBaseUrl}/chat/completions";
    }

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (NormalizedProvider is not ("deepseek" or "openai" or "anthropic"))
        {
            errors.Add("Llm__Provider должен быть deepseek, openai или anthropic.");
        }

        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            errors.Add("Не задан API-ключ языковой модели. Укажите переменную окружения Llm__ApiKey.");
        }

        if (TimeoutSeconds is < 5 or > 300)
        {
            errors.Add("Llm__TimeoutSeconds должен быть в диапазоне от 5 до 300 секунд.");
        }

        if (MaxOutputTokens is < 256 or > 16_000)
        {
            errors.Add("Llm__MaxOutputTokens должен быть в диапазоне от 256 до 16000.");
        }

        if (!Uri.TryCreate(ResolveEndpoint(), UriKind.Absolute, out var endpoint)
            || (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps))
        {
            errors.Add("Llm__BaseUrl должен быть корректным абсолютным HTTP(S)-адресом.");
        }

        return errors;
    }
}

public sealed class LlmOptionsValidator : IValidateOptions<LlmOptions>
{
    public ValidateOptionsResult Validate(string? name, LlmOptions options)
    {
        var errors = options.Validate();
        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
