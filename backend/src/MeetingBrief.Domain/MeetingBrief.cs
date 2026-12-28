using System.Text;

namespace MeetingBrief.Domain;

/// <summary>
/// Aggregate root of a processed meeting. It moves through a small state machine:
/// Processing -> Completed or Processing -> Failed.
/// </summary>
public sealed class MeetingBrief
{
    private const int TitleMaxLength = 76;
    private readonly List<MeetingTask> _tasks = [];

    private MeetingBrief(
        Guid id,
        string transcript,
        string title,
        string summary,
        IEnumerable<MeetingTask> tasks,
        string model,
        BriefStatus status,
        string? errorCode,
        DateTimeOffset createdAt,
        DateTimeOffset? completedAt)
    {
        Id = id;
        Transcript = transcript;
        Title = title;
        Summary = summary;
        _tasks.AddRange(tasks);
        Model = model;
        Status = status;
        ErrorCode = errorCode;
        CreatedAt = createdAt;
        CompletedAt = completedAt;
    }

    public Guid Id { get; }
    public string Transcript { get; }
    public string Title { get; private set; }
    public string Summary { get; private set; }
    public IReadOnlyList<MeetingTask> Tasks => _tasks;
    public string Model { get; private set; }
    public BriefStatus Status { get; private set; }
    public string? ErrorCode { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public long? DurationMs => CompletedAt is null
        ? null
        : (long)Math.Max(0, (CompletedAt.Value - CreatedAt).TotalMilliseconds);

    public static MeetingBrief Start(string transcript, DateTimeOffset now)
    {
        return new MeetingBrief(
            id: Guid.NewGuid(),
            transcript: transcript,
            title: string.Empty,
            summary: string.Empty,
            tasks: [],
            model: string.Empty,
            status: BriefStatus.Processing,
            errorCode: null,
            createdAt: now.ToUniversalTime(),
            completedAt: null);
    }

    public static MeetingBrief Restore(
        Guid id,
        string transcript,
        string title,
        string summary,
        IEnumerable<MeetingTask> tasks,
        string model,
        BriefStatus status,
        string? errorCode,
        DateTimeOffset createdAt,
        DateTimeOffset? completedAt)
    {
        return new MeetingBrief(id, transcript, title, summary, tasks, model, status, errorCode, createdAt, completedAt);
    }

    public void Complete(
        string summary,
        IEnumerable<MeetingTask> tasks,
        string model,
        DateTimeOffset now)
    {
        EnsureProcessing();

        if (string.IsNullOrWhiteSpace(summary))
        {
            throw new InvalidMeetingBriefStateException("Нельзя завершить встречу без резюме.");
        }

        var normalizedTasks = tasks
            .Select(task => task with { Title = task.Title.Trim() })
            .Where(task => task.Title.Length > 0)
            .ToList();

        Summary = summary.Trim();
        Title = BuildTitle(Summary);
        _tasks.Clear();
        _tasks.AddRange(normalizedTasks);
        Model = string.IsNullOrWhiteSpace(model) ? "unknown" : model.Trim();
        Status = BriefStatus.Completed;
        ErrorCode = null;
        CompletedAt = now.ToUniversalTime();
    }

    public void Fail(string errorCode, DateTimeOffset now)
    {
        EnsureProcessing();

        ErrorCode = string.IsNullOrWhiteSpace(errorCode) ? "llm_error" : errorCode.Trim();
        Status = BriefStatus.Failed;
        CompletedAt = now.ToUniversalTime();
    }

    private void EnsureProcessing()
    {
        if (Status != BriefStatus.Processing)
        {
            throw new InvalidMeetingBriefStateException(
                $"Встреча уже находится в статусе {Status} и не может быть изменена.");
        }
    }

    /// <summary>
    /// Builds a short human-readable title for the history list from the first
    /// sentence of the summary.
    /// </summary>
    private static string BuildTitle(string summary)
    {
        var firstSentence = summary
            .Split(['\n', '\r', '.', '!', '?', '…'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault() ?? "Итоги встречи";

        if (firstSentence.Length <= TitleMaxLength)
        {
            return firstSentence;
        }

        var builder = new StringBuilder();
        foreach (var word in firstSentence.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (builder.Length + word.Length + 1 > TitleMaxLength - 1)
            {
                break;
            }

            if (builder.Length > 0)
            {
                builder.Append(' ');
            }

            builder.Append(word);
        }

        return (builder.Length > 0 ? builder.ToString() : firstSentence[..(TitleMaxLength - 1)]).TrimEnd(',', ':', ';', ' ') + "…";
    }
}
