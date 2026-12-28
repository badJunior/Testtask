using MeetingBrief.Application.Abstractions;
using MeetingBrief.Application.Exceptions;
using MeetingBrief.Application.Models;
using MeetingBrief.Domain;
using MeetingBriefEntity = MeetingBrief.Domain.MeetingBrief;
using Microsoft.Extensions.Logging;

namespace MeetingBrief.Application.Services;

/// <summary>
/// Application service: the single entry point for meeting brief use cases.
/// It validates input, coordinates the repository and the summarizer, and
/// keeps the brief state consistent even when the model call fails.
/// </summary>
public sealed class MeetingBriefService(
    IMeetingBriefRepository repository,
    IMeetingSummarizer summarizer,
    TimeProvider timeProvider,
    ILogger<MeetingBriefService> logger)
{
    public const int MaxHistoryItems = 20;
    private const int SummaryPreviewLength = 150;

    public async Task<MeetingBriefDto> ProcessAsync(
        ProcessMeetingCommand command,
        CancellationToken cancellationToken)
    {
        var transcript = TranscriptRules.Normalize(command.Transcript);
        var brief = MeetingBriefEntity.Start(transcript, timeProvider.GetUtcNow());

        await repository.AddAsync(brief, cancellationToken);

        try
        {
            var draft = await summarizer.SummarizeAsync(transcript, cancellationToken);

            var tasks = draft.Tasks.Select(task =>
                new MeetingTask(task.Title, task.Assignee, task.Deadline));

            brief.Complete(draft.Summary, tasks, draft.Model, timeProvider.GetUtcNow());
            await repository.UpdateAsync(brief, cancellationToken);

            logger.LogInformation(
                "Meeting brief {BriefId} completed with model {Model} in {DurationMs} ms and {TaskCount} tasks",
                brief.Id,
                brief.Model,
                brief.DurationMs,
                brief.Tasks.Count);

            return ToDto(brief);
        }
        catch (MeetingSummarizationException exception)
        {
            await MarkAsFailedAsync(brief, exception.Code);
            throw;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await MarkAsFailedAsync(brief, MeetingSummarizationException.UnexpectedCode);
            throw new MeetingSummarizationException(
                MeetingSummarizationException.UnexpectedCode,
                "Не удалось обработать ответ языковой модели.",
                exception);
        }
    }

    public async Task<IReadOnlyList<MeetingBriefListItemDto>> GetRecentAsync(
        int limit,
        CancellationToken cancellationToken)
    {
        var safeLimit = Math.Clamp(limit, 1, MaxHistoryItems);
        var briefs = await repository.GetRecentCompletedAsync(safeLimit, cancellationToken);

        return briefs
            .Select(brief => new MeetingBriefListItemDto(
                brief.Id,
                brief.Title,
                BuildPreview(brief.Summary),
                brief.Tasks.Count,
                brief.Model,
                brief.CreatedAt))
            .ToList();
    }

    public async Task<MeetingBriefDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var brief = await repository.GetByIdAsync(id, cancellationToken);

        if (brief is null || brief.Status != BriefStatus.Completed)
        {
            throw new MeetingBriefNotFoundException(id);
        }

        return ToDto(brief);
    }

    private async Task MarkAsFailedAsync(MeetingBriefEntity brief, string errorCode)
    {
        try
        {
            brief.Fail(errorCode, timeProvider.GetUtcNow());
            await repository.UpdateAsync(brief, CancellationToken.None);
        }
        catch (Exception exception)
        {
            // The original failure is more important to the caller than a
            // secondary persistence problem while recording the failure.
            logger.LogError(exception, "Could not persist failed state for meeting brief {BriefId}", brief.Id);
        }
    }

    private static MeetingBriefDto ToDto(MeetingBriefEntity brief)
    {
        var tasks = brief.Tasks
            .Select(task => new MeetingTaskDto(task.Title, task.Assignee, task.Deadline))
            .ToList();

        return new MeetingBriefDto(
            brief.Id,
            brief.Title,
            brief.Summary,
            tasks,
            brief.Model,
            brief.CreatedAt,
            brief.DurationMs ?? 0);
    }

    private static string BuildPreview(string summary)
    {
        var singleLine = string.Join(' ', summary.Split(
            [' ', '\n', '\r', '\t'],
            StringSplitOptions.RemoveEmptyEntries));

        if (singleLine.Length <= SummaryPreviewLength)
        {
            return singleLine;
        }

        var cut = singleLine.LastIndexOf(' ', SummaryPreviewLength);
        if (cut < SummaryPreviewLength / 2)
        {
            cut = SummaryPreviewLength;
        }

        return singleLine[..cut].TrimEnd(',', ':', ';', '.', ' ') + "…";
    }
}
