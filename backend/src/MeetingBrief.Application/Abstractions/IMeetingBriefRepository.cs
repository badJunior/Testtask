using MeetingBrief.Domain;
using MeetingBriefEntity = MeetingBrief.Domain.MeetingBrief;

namespace MeetingBrief.Application.Abstractions;

public interface IMeetingBriefRepository
{
    /// <summary>Persists a new brief and saves changes immediately.</summary>
    Task AddAsync(MeetingBriefEntity brief, CancellationToken cancellationToken);

    /// <summary>Persists the current state of an existing brief and saves changes.</summary>
    Task UpdateAsync(MeetingBriefEntity brief, CancellationToken cancellationToken);

    Task<MeetingBriefEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<MeetingBriefEntity>> GetRecentCompletedAsync(int limit, CancellationToken cancellationToken);
}
