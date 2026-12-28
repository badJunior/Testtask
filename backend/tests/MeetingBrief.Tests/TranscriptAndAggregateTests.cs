using MeetingBrief.Domain;
using MeetingBriefEntity = MeetingBrief.Domain.MeetingBrief;

namespace MeetingBrief.Tests;

public sealed class TranscriptRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \t\r\n  ")]
    public void Normalize_WhenTranscriptIsBlank_ThrowsEmptyTranscriptException(string? transcript)
    {
        Assert.Throws<EmptyTranscriptException>(() => TranscriptRules.Normalize(transcript));
    }

    [Fact]
    public void Normalize_TrimsSurroundingWhitespace()
    {
        var result = TranscriptRules.Normalize("\n  Привет, команда!  \t");

        Assert.Equal("Привет, команда!", result);
    }

    [Fact]
    public void Normalize_WhenTextIsAtLimit_ReturnsIt()
    {
        var transcript = new string('а', TranscriptRules.MaxLength);

        var result = TranscriptRules.Normalize(transcript);

        Assert.Equal(TranscriptRules.MaxLength, result.Length);
    }

    [Fact]
    public void Normalize_WhenTextExceedsLimit_ThrowsWithDetails()
    {
        var transcript = new string('а', TranscriptRules.MaxLength + 1);

        var exception = Assert.Throws<TranscriptTooLongException>(() => TranscriptRules.Normalize(transcript));

        Assert.Equal(TranscriptRules.MaxLength, exception.MaxLength);
        Assert.Equal(TranscriptRules.MaxLength + 1, exception.ActualLength);
    }
}

public sealed class MeetingBriefAggregateTests
{
    private static readonly DateTimeOffset Start = new(2026, 5, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Start_CreatesBriefInProcessingState()
    {
        var brief = MeetingBriefEntity.Start("Текст встречи", Start);

        Assert.NotEqual(Guid.Empty, brief.Id);
        Assert.Equal(BriefStatus.Processing, brief.Status);
        Assert.Empty(brief.Tasks);
        Assert.Null(brief.CompletedAt);
        Assert.Null(brief.DurationMs);
    }

    [Fact]
    public void Complete_MovesToCompletedAndBuildsTitleAndDuration()
    {
        var brief = MeetingBriefEntity.Start("Текст встречи", Start);

        brief.Complete(
            "  Команда договорилась выпустить первую версию в пятницу. Аня подготовит макет.\nБорис проверит форму.  ",
            [
                new MeetingTask("  Подготовить макет  ", "Аня", null),
                new MeetingTask("   ", "Борис", "пятница"),
                new MeetingTask("Проверить форму", "Борис", null)
            ],
            "deepseek-chat",
            Start.AddSeconds(4.2));

        Assert.Equal(BriefStatus.Completed, brief.Status);
        Assert.Equal("Команда договорилась выпустить первую версию в пятницу", brief.Title);
        Assert.Equal(4200, brief.DurationMs);
        Assert.Equal(2, brief.Tasks.Count);
        Assert.Equal("Подготовить макет", brief.Tasks[0].Title);
        Assert.Null(brief.Tasks[0].Deadline);
        Assert.Equal("deepseek-chat", brief.Model);
    }

    [Fact]
    public void Complete_WhenSummaryIsBlank_ThrowsAndKeepsProcessing()
    {
        var brief = MeetingBriefEntity.Start("Текст встречи", Start);

        Assert.Throws<InvalidMeetingBriefStateException>(() =>
            brief.Complete("   ", [], "model", Start.AddSeconds(1)));

        Assert.Equal(BriefStatus.Processing, brief.Status);
    }

    [Fact]
    public void Complete_CalledTwice_Throws()
    {
        var brief = MeetingBriefEntity.Start("Текст встречи", Start);
        brief.Complete("Резюме.", [], "model", Start.AddSeconds(1));

        Assert.Throws<InvalidMeetingBriefStateException>(() =>
            brief.Complete("Ещё резюме.", [], "model", Start.AddSeconds(2)));
    }

    [Fact]
    public void Fail_SetsFailedStateAndErrorCode()
    {
        var brief = MeetingBriefEntity.Start("Текст встречи", Start);

        brief.Fail("llm_timeout", Start.AddSeconds(60));

        Assert.Equal(BriefStatus.Failed, brief.Status);
        Assert.Equal("llm_timeout", brief.ErrorCode);
        Assert.Equal(60_000, brief.DurationMs);
    }

    [Fact]
    public void Complete_WhenTitleIsLong_TruncatesAtWordBoundary()
    {
        var brief = MeetingBriefEntity.Start("Текст", Start);
        var longSentence = string.Join(' ', Enumerable.Repeat("договорённость", 12)) + ". Следующее предложение.";

        brief.Complete(longSentence, [], "model", Start.AddSeconds(1));

        Assert.True(brief.Title.Length <= 77);
        Assert.EndsWith("…", brief.Title);
        Assert.DoesNotContain("Следующее", brief.Title);
    }
}
