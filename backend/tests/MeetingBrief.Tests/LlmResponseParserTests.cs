using MeetingBrief.Infrastructure.Llm;

namespace MeetingBrief.Tests;

public sealed class LlmResponseParserTests
{
    [Fact]
    public void Parse_ValidJson_ReturnsSummaryAndTasks()
    {
        const string json = """
            {
              "summary": "Команда договорилась выпустить первую версию в пятницу.",
              "tasks": [
                { "title": "Подготовить макет", "assignee": "Аня", "deadline": null },
                { "title": "Проверить форму", "assignee": "Борис", "deadline": "до четверга" }
              ]
            }
            """;

        var draft = LlmResponseParser.Parse(json, "deepseek-chat");

        Assert.Equal("Команда договорилась выпустить первую версию в пятницу.", draft.Summary);
        Assert.Equal("deepseek-chat", draft.Model);
        Assert.Collection(
            draft.Tasks,
            task =>
            {
                Assert.Equal("Подготовить макет", task.Title);
                Assert.Equal("Аня", task.Assignee);
                Assert.Null(task.Deadline);
            },
            task =>
            {
                Assert.Equal("Проверить форму", task.Title);
                Assert.Equal("Борис", task.Assignee);
                Assert.Equal("до четверга", task.Deadline);
            });
    }

    [Fact]
    public void Parse_JsonInsideMarkdownFenceAndPreamble_IsAccepted()
    {
        const string content = """
            Вот результат:
            ```json
            {"summary":"Коротко о встрече.","tasks":[]}
            ```
            """;

        var draft = LlmResponseParser.Parse(content, "model");

        Assert.Equal("Коротко о встрече.", draft.Summary);
        Assert.Empty(draft.Tasks);
    }

    [Fact]
    public void Parse_TasksMissingOrNull_ReturnsEmptyList()
    {
        var withoutTasks = LlmResponseParser.Parse("""{"summary":"Резюме."}""", "model");
        var withNullTasks = LlmResponseParser.Parse("""{"summary":"Резюме.","tasks":null}""", "model");

        Assert.Empty(withoutTasks.Tasks);
        Assert.Empty(withNullTasks.Tasks);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("NULL")]
    [InlineData("не указан")]
    [InlineData("Не указана")]
    [InlineData("—")]
    [InlineData("-")]
    [InlineData("   ")]
    public void Parse_PlaceholderAssigneeAndDeadline_AreNormalizedToNull(string placeholder)
    {
        var json = $$"""
            {"summary":"Резюме.","tasks":[{"title":"Сделать","assignee":"{{placeholder}}","deadline":"{{placeholder}}"}]}
            """;

        var draft = LlmResponseParser.Parse(json, "model");

        var task = Assert.Single(draft.Tasks);
        Assert.Null(task.Assignee);
        Assert.Null(task.Deadline);
    }

    [Fact]
    public void Parse_CaseInsensitiveKeysAndStringTasks_AreAccepted()
    {
        const string json = """{"Summary":"Резюме.","Tasks":["Позвонить клиенту",{"Title":"  Обновить смету  ","Assignee":"Ирина"}]}""";

        var draft = LlmResponseParser.Parse(json, "model");

        Assert.Equal("Резюме.", draft.Summary);
        Assert.Collection(
            draft.Tasks,
            task =>
            {
                Assert.Equal("Позвонить клиенту", task.Title);
                Assert.Null(task.Assignee);
            },
            task =>
            {
                Assert.Equal("Обновить смету", task.Title);
                Assert.Equal("Ирина", task.Assignee);
            });
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Не JSON")]
    [InlineData("{broken")]
    [InlineData("[]")]
    public void Parse_InvalidContent_ThrowsParseException(string content)
    {
        Assert.Throws<LlmResponseParseException>(() => LlmResponseParser.Parse(content, "model"));
    }

    [Fact]
    public void Parse_MissingOrBlankSummary_ThrowsParseException()
    {
        Assert.Throws<LlmResponseParseException>(() => LlmResponseParser.Parse("""{"tasks":[]}""", "model"));
        Assert.Throws<LlmResponseParseException>(() => LlmResponseParser.Parse("""{"summary":"  ","tasks":[]}""", "model"));
    }

    [Fact]
    public void Parse_TasksNotArray_ThrowsParseException()
    {
        Assert.Throws<LlmResponseParseException>(() =>
            LlmResponseParser.Parse("""{"summary":"Резюме.","tasks":"сделать всё"}""", "model"));
    }
}

public sealed class MeetingPromptTests
{
    [Fact]
    public void SystemPrompt_ContainsDeadlineGuardAndJsonContract()
    {
        Assert.Contains("deadline", MeetingPrompt.System);
        Assert.Contains("НИКОГДА не переноси на задачу срок релиза", MeetingPrompt.System);
        Assert.Contains("\"summary\"", MeetingPrompt.System);
        Assert.Contains("\"tasks\"", MeetingPrompt.System);
        Assert.Contains("\"tasks\": []", MeetingPrompt.System);
    }

    [Fact]
    public void BuildUserPrompt_WrapsTranscriptInDataTag()
    {
        var prompt = MeetingPrompt.BuildUserPrompt("Аня подготовит макет.");

        Assert.Contains("<transcript>", prompt);
        Assert.Contains("Аня подготовит макет.", prompt);
        Assert.Contains("</transcript>", prompt);
    }
}
