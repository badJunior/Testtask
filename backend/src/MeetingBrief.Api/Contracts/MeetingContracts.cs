using MeetingBrief.Application.Models;

namespace MeetingBrief.Api.Contracts;

public sealed record ProcessMeetingRequest(string? Transcript);

public sealed record MeetingTaskResponse(string Title, string? Assignee, string? Deadline);

public sealed record MeetingBriefResponse(
    Guid Id,
    string Title,
    string Summary,
    IReadOnlyList<MeetingTaskResponse> Tasks,
    string Model,
    DateTimeOffset CreatedAt,
    long DurationMs)
{
    public static MeetingBriefResponse From(MeetingBriefDto dto)
    {
        return new MeetingBriefResponse(
            dto.Id,
            dto.Title,
            dto.Summary,
            dto.Tasks.Select(task => new MeetingTaskResponse(task.Title, task.Assignee, task.Deadline)).ToList(),
            dto.Model,
            dto.CreatedAt,
            dto.DurationMs);
    }
}

public sealed record MeetingBriefListItemResponse(
    Guid Id,
    string Title,
    string SummaryPreview,
    int TaskCount,
    string Model,
    DateTimeOffset CreatedAt)
{
    public static MeetingBriefListItemResponse From(MeetingBriefListItemDto dto)
    {
        return new MeetingBriefListItemResponse(
            dto.Id,
            dto.Title,
            dto.SummaryPreview,
            dto.TaskCount,
            dto.Model,
            dto.CreatedAt);
    }
}

public sealed record MeetingBriefListResponse(IReadOnlyList<MeetingBriefListItemResponse> Items);
