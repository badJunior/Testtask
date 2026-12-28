namespace MeetingBrief.Application.Abstractions;

public interface IMeetingSummarizer
{
    /// <summary>
    /// Sends the transcript to the configured language model and returns
    /// the structured summary and task list.
    /// </summary>
    Task<MeetingSummaryDraft> SummarizeAsync(string transcript, CancellationToken cancellationToken);
}

public sealed record MeetingSummaryDraft(
    string Summary,
    IReadOnlyList<MeetingTaskDraft> Tasks,
    string Model);

public sealed record MeetingTaskDraft(
    string Title,
    string? Assignee,
    string? Deadline);
