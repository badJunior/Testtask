namespace MeetingBrief.Domain;

/// <summary>
/// A concrete action item. Assignee and deadline are optional on purpose:
/// they exist only when the meeting participants named them explicitly.
/// </summary>
public sealed record MeetingTask(string Title, string? Assignee, string? Deadline);
