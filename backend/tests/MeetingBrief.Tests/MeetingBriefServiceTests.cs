using MeetingBrief.Application.Abstractions;
using MeetingBrief.Application.Exceptions;
using MeetingBrief.Application.Models;
using MeetingBrief.Application.Services;
using MeetingBrief.Domain;
using MeetingBriefEntity = MeetingBrief.Domain.MeetingBrief;
using Microsoft.Extensions.Logging.Abstractions;

namespace MeetingBrief.Tests;

public sealed class MeetingBriefServiceTests
{
    private static readonly DateTimeOffset Start = new(2026, 5, 12, 10, 0, 0, TimeSpan.Zero);

    private static MeetingBriefService CreateService(
        InMemoryMeetingBriefRepository repository,
        FakeMeetingSummarizer summarizer,
        FakeTimeProvider? timeProvider = null)
    {
        return new MeetingBriefService(
            repository,
            summarizer,
            timeProvider ?? new FakeTimeProvider(Start),
            NullLogger<MeetingBriefService>.Instance);
    }

    private static FakeMeetingSummarizer SuccessfulSummarizer(string summary = "Команда договорилась выпустить первую версию в пятницу.") =>
        new((_, _) => Task.FromResult(new MeetingSummaryDraft(
            summary,
            [
                new MeetingTaskDraft("Подготовить макет", "Аня", null),
                new MeetingTaskDraft("Проверить форму", "Борис", null)
            ],
            "deepseek-chat")));

    [Fact]
    public async Task ProcessAsync_WithValidTranscript_ReturnsCompletedBrief()
    {
        var repository = new InMemoryMeetingBriefRepository();
        var time = new FakeTimeProvider(Start);
        var summarizer = new FakeMeetingSummarizer((_, _) =>
        {
            time.Now = Start.AddSeconds(3);
            return Task.FromResult(new MeetingSummaryDraft(
                "Команда договорилась выпустить первую версию в пятницу.",
                [
                    new MeetingTaskDraft("Подготовить макет", "Аня", null),
                    new MeetingTaskDraft("Проверить форму", "Борис", null)
                ],
                "deepseek-chat"));
        });
        var service = CreateService(repository, summarizer, time);

        var result = await service.ProcessAsync(new ProcessMeetingCommand("  Текст встречи  "), CancellationToken.None);

        Assert.Equal("Команда договорилась выпустить первую версию в пятницу", result.Title);
        Assert.Equal("Команда договорилась выпустить первую версию в пятницу.", result.Summary);
        Assert.Equal(2, result.Tasks.Count);
        Assert.Equal("Аня", result.Tasks[0].Assignee);
        Assert.Null(result.Tasks[0].Deadline);
        Assert.Equal("deepseek-chat", result.Model);
        Assert.Equal(3000, result.DurationMs);
        Assert.Equal("Текст встречи", summarizer.LastTranscript);
        Assert.Equal(1, repository.AddCalls);
        Assert.Equal(1, repository.UpdateCalls);
        Assert.Equal(BriefStatus.Completed, repository.Items.Single().Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n\t ")]
    public async Task ProcessAsync_WithBlankTranscript_DoesNotCallModelOrRepository(string? transcript)
    {
        var repository = new InMemoryMeetingBriefRepository();
        var summarizer = SuccessfulSummarizer();
        var service = CreateService(repository, summarizer);

        await Assert.ThrowsAsync<EmptyTranscriptException>(() =>
            service.ProcessAsync(new ProcessMeetingCommand(transcript), CancellationToken.None));

        Assert.Equal(0, summarizer.Calls);
        Assert.Equal(0, repository.AddCalls);
        Assert.Equal(0, repository.UpdateCalls);
    }

    [Fact]
    public async Task ProcessAsync_WithTooLongTranscript_DoesNotCallModelOrRepository()
    {
        var repository = new InMemoryMeetingBriefRepository();
        var summarizer = SuccessfulSummarizer();
        var service = CreateService(repository, summarizer);

        await Assert.ThrowsAsync<TranscriptTooLongException>(() =>
            service.ProcessAsync(
                new ProcessMeetingCommand(new string('а', TranscriptRules.MaxLength + 1)),
                CancellationToken.None));

        Assert.Equal(0, summarizer.Calls);
        Assert.Equal(0, repository.AddCalls);
    }

    [Fact]
    public async Task ProcessAsync_WhenNoTasks_ReturnsEmptyTaskList()
    {
        var repository = new InMemoryMeetingBriefRepository();
        var summarizer = new FakeMeetingSummarizer((_, _) => Task.FromResult(new MeetingSummaryDraft(
            "Команда обсудила итоги квартала и решила не менять план.",
            [],
            "deepseek-chat")));
        var service = CreateService(repository, summarizer);

        var result = await service.ProcessAsync(new ProcessMeetingCommand("Обсудили итоги квартала."), CancellationToken.None);

        Assert.Empty(result.Tasks);
        Assert.Equal(BriefStatus.Completed, repository.Items.Single().Status);
    }

    [Fact]
    public async Task ProcessAsync_WhenModelTimesOut_MarksBriefFailedAndRethrows()
    {
        var repository = new InMemoryMeetingBriefRepository();
        var summarizer = new FakeMeetingSummarizer((_, _) =>
            throw new MeetingSummarizationException(MeetingSummarizationException.TimeoutCode, "timeout"));
        var time = new FakeTimeProvider(Start);
        var service = CreateService(repository, summarizer, time);

        var exception = await Assert.ThrowsAsync<MeetingSummarizationException>(() =>
            service.ProcessAsync(new ProcessMeetingCommand("Текст встречи"), CancellationToken.None));

        Assert.Equal(MeetingSummarizationException.TimeoutCode, exception.Code);
        var stored = repository.Items.Single();
        Assert.Equal(BriefStatus.Failed, stored.Status);
        Assert.Equal(MeetingSummarizationException.TimeoutCode, stored.ErrorCode);
        Assert.NotNull(stored.CompletedAt);
        Assert.Equal(1, repository.AddCalls);
        Assert.Equal(1, repository.UpdateCalls);
    }

    [Fact]
    public async Task ProcessAsync_WhenSummarizerReturnsEmptySummary_MarksBriefFailed()
    {
        var repository = new InMemoryMeetingBriefRepository();
        var summarizer = new FakeMeetingSummarizer((_, _) => Task.FromResult(new MeetingSummaryDraft(
            "   ", [], "deepseek-chat")));
        var service = CreateService(repository, summarizer);

        var exception = await Assert.ThrowsAsync<MeetingSummarizationException>(() =>
            service.ProcessAsync(new ProcessMeetingCommand("Текст встречи"), CancellationToken.None));

        Assert.Equal(MeetingSummarizationException.UnexpectedCode, exception.Code);
        Assert.Equal(BriefStatus.Failed, repository.Items.Single().Status);
    }

    [Fact]
    public async Task GetByIdAsync_WhenBriefIsMissingOrNotCompleted_ThrowsNotFound()
    {
        var repository = new InMemoryMeetingBriefRepository();
        var processing = MeetingBriefEntity.Start("Текст", Start);
        repository.Seed(processing);
        var service = CreateService(repository, SuccessfulSummarizer());

        await Assert.ThrowsAsync<MeetingBriefNotFoundException>(() =>
            service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
        await Assert.ThrowsAsync<MeetingBriefNotFoundException>(() =>
            service.GetByIdAsync(processing.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetRecentAsync_ReturnsOnlyCompletedBriefsWithPreviewAndTaskCount()
    {
        var repository = new InMemoryMeetingBriefRepository();
        var older = MeetingBriefEntity.Start("Первая", Start);
        older.Complete(new string('а', 400), [new MeetingTask("Сделать", "Аня", null)], "model", Start.AddSeconds(1));
        var newer = MeetingBriefEntity.Start("Вторая", Start.AddHours(1));
        newer.Complete("Короткое резюме.", [], "model", Start.AddHours(1).AddSeconds(1));
        var failed = MeetingBriefEntity.Start("Третья", Start.AddHours(2));
        failed.Fail("llm_timeout", Start.AddHours(2).AddSeconds(1));
        repository.Seed(older);
        repository.Seed(newer);
        repository.Seed(failed);
        var service = CreateService(repository, SuccessfulSummarizer());

        var result = await service.GetRecentAsync(10, CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal("Короткое резюме", result[0].Title);
        Assert.Equal(0, result[0].TaskCount);
        Assert.Equal(1, result[1].TaskCount);
        Assert.EndsWith("…", result[1].SummaryPreview);
        Assert.True(result[1].SummaryPreview.Length <= 151);
    }
}
