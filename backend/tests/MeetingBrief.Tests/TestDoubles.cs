using MeetingBrief.Application.Abstractions;
using MeetingBrief.Domain;
using MeetingBriefEntity = MeetingBrief.Domain.MeetingBrief;

namespace MeetingBrief.Tests;

internal sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class FakeMeetingSummarizer : IMeetingSummarizer
{
    private readonly Func<string, CancellationToken, Task<MeetingSummaryDraft>> _handler;

    public FakeMeetingSummarizer(Func<string, CancellationToken, Task<MeetingSummaryDraft>> handler)
    {
        _handler = handler;
    }

    public int Calls { get; private set; }
    public string? LastTranscript { get; private set; }

    public Task<MeetingSummaryDraft> SummarizeAsync(string transcript, CancellationToken cancellationToken)
    {
        Calls++;
        LastTranscript = transcript;
        return _handler(transcript, cancellationToken);
    }
}

internal sealed class InMemoryMeetingBriefRepository : IMeetingBriefRepository
{
    private readonly List<MeetingBriefEntity> _items = [];

    public int AddCalls { get; private set; }
    public int UpdateCalls { get; private set; }
    public IReadOnlyList<MeetingBriefEntity> Items => _items;

    public Task AddAsync(MeetingBriefEntity brief, CancellationToken cancellationToken)
    {
        AddCalls++;
        _items.Add(brief);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(MeetingBriefEntity brief, CancellationToken cancellationToken)
    {
        UpdateCalls++;
        return Task.CompletedTask;
    }

    public Task<MeetingBriefEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return Task.FromResult(_items.SingleOrDefault(item => item.Id == id));
    }

    public Task<IReadOnlyList<MeetingBriefEntity>> GetRecentCompletedAsync(int limit, CancellationToken cancellationToken)
    {
        IReadOnlyList<MeetingBriefEntity> result = _items
            .Where(item => item.Status == BriefStatus.Completed)
            .OrderByDescending(item => item.CreatedAt)
            .Take(limit)
            .ToList();
        return Task.FromResult(result);
    }

    public void Seed(MeetingBriefEntity brief) => _items.Add(brief);
}
