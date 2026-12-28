using System.Text.Json;
using MeetingBrief.Application.Abstractions;

namespace MeetingBrief.Infrastructure.Llm;

public sealed class LlmResponseParseException(string message, Exception? innerException = null)
    : Exception(message, innerException);

/// <summary>
/// Tolerant parser for the JSON contract returned by the model. It accepts
/// markdown fences or short preamble text around the object, case-insensitive
/// keys and plain-string tasks, but still enforces the required shape.
/// </summary>
public static class LlmResponseParser
{
    private static readonly HashSet<string> EmptyValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "null", "none", "n/a", "не указан", "не указана", "не указано",
        "не назначен", "не назначена", "не назначено", "нет", "—", "–", "-"
    };

    public static MeetingSummaryDraft Parse(string? content, string fallbackModel)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new LlmResponseParseException("Языковая модель вернула пустой ответ.");
        }

        var json = ExtractJsonObject(content);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });
        }
        catch (JsonException exception)
        {
            throw new LlmResponseParseException("Ответ языковой модели не является корректным JSON.", exception);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new LlmResponseParseException("Ожидался JSON-объект с полями summary и tasks.");
            }

            var summary = ReadString(root, "summary")?.Trim();
            if (string.IsNullOrWhiteSpace(summary))
            {
                throw new LlmResponseParseException("В ответе языковой модели отсутствует резюме встречи.");
            }

            var tasks = ReadTasks(root);
            return new MeetingSummaryDraft(summary, tasks, fallbackModel);
        }
    }

    private static string ExtractJsonObject(string content)
    {
        var text = content.Trim().TrimStart('\uFEFF');

        if (text.StartsWith("```", StringComparison.Ordinal))
        {
            var firstLineEnd = text.IndexOf('\n');
            text = firstLineEnd >= 0 ? text[(firstLineEnd + 1)..] : string.Empty;

            var closingFence = text.LastIndexOf("```", StringComparison.Ordinal);
            if (closingFence >= 0)
            {
                text = text[..closingFence];
            }

            text = text.Trim();
        }

        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            throw new LlmResponseParseException("В ответе языковой модели не найден JSON-объект.");
        }

        return text[start..(end + 1)];
    }

    private static List<MeetingTaskDraft> ReadTasks(JsonElement root)
    {
        if (!TryGetProperty(root, "tasks", out var tasksElement) || tasksElement.ValueKind == JsonValueKind.Null)
        {
            return [];
        }

        if (tasksElement.ValueKind != JsonValueKind.Array)
        {
            throw new LlmResponseParseException("Поле tasks в ответе языковой модели должно быть массивом.");
        }

        var tasks = new List<MeetingTaskDraft>();

        foreach (var item in tasksElement.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                AddTask(tasks, item.GetString(), null, null);
                continue;
            }

            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            AddTask(
                tasks,
                ReadString(item, "title"),
                ReadString(item, "assignee"),
                ReadString(item, "deadline"));
        }

        return tasks;
    }

    private static void AddTask(List<MeetingTaskDraft> tasks, string? title, string? assignee, string? deadline)
    {
        var normalizedTitle = title?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle))
        {
            return;
        }

        tasks.Add(new MeetingTaskDraft(
            normalizedTitle,
            CleanOptional(assignee),
            CleanOptional(deadline)));
    }

    private static string? CleanOptional(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim().Trim('"', '\'').Trim();
        if (trimmed.Length == 0 || EmptyValues.Contains(trimmed))
        {
            return null;
        }

        return trimmed;
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        if (!TryGetProperty(element, propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString(),
            JsonValueKind.Number => property.GetRawText(),
            _ => null
        };
    }

    private static bool TryGetProperty(JsonElement element, string propertyName, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}
