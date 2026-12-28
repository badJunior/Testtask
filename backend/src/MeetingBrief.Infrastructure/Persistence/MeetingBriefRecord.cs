using MeetingBrief.Domain;

namespace MeetingBrief.Infrastructure.Persistence;

/// <summary>EF Core persistence model for a meeting brief.</summary>
public sealed class MeetingBriefRecord
{
    public Guid Id { get; set; }
    public string Transcript { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public BriefStatus Status { get; set; }
    public string? ErrorCode { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public List<MeetingTaskRecord> Tasks { get; set; } = [];
}

/// <summary>EF Core persistence model for a single action item.</summary>
public sealed class MeetingTaskRecord
{
    public Guid Id { get; set; }
    public Guid MeetingBriefId { get; set; }
    public int Position { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public string? Deadline { get; set; }
}
