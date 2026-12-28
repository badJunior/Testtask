namespace MeetingBrief.Application.Models;

public sealed record ProcessMeetingCommand(string? Transcript);

public sealed record MeetingTaskDto(string Title, string? Assignee, string? Deadline);

public sealed record MeetingBriefDto(
    Guid Id,
    string Title,
    string Summary,
    IReadOnlyList<MeetingTaskDto> Tasks,
    string Model,
    DateTimeOffset CreatedAt,
    long DurationMs);

public sealed record MeetingBriefListItemDto(
    Guid Id,
    string Title,
    string SummaryPreview,
    int TaskCount,
    string Model,
    DateTimeOffset CreatedAt);
