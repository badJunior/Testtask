using MeetingBrief.Application.Abstractions;
using MeetingBrief.Domain;
using MeetingBriefEntity = MeetingBrief.Domain.MeetingBrief;
using Microsoft.EntityFrameworkCore;

namespace MeetingBrief.Infrastructure.Persistence;

public sealed class MeetingBriefRepository(MeetingBriefDbContext dbContext) : IMeetingBriefRepository
{
    public async Task AddAsync(MeetingBriefEntity brief, CancellationToken cancellationToken)
    {
        dbContext.MeetingBriefs.Add(ToRecord(brief));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(MeetingBriefEntity brief, CancellationToken cancellationToken)
    {
        var record = await dbContext.MeetingBriefs
            .Include(x => x.Tasks)
            .SingleAsync(x => x.Id == brief.Id, cancellationToken);

        record.Title = brief.Title;
        record.Summary = brief.Summary;
        record.Model = brief.Model;
        record.Status = brief.Status;
        record.ErrorCode = brief.ErrorCode;
        record.CompletedAt = brief.CompletedAt;

        // The task list is replaced as a whole: it is small and changes only
        // when a brief moves from Processing to Completed.
        // New rows are added through the DbSet explicitly: client-generated
        // Guid keys discovered only through a navigation collection would be
        // treated by EF Core as existing rows (UPDATE instead of INSERT).
        dbContext.MeetingTasks.RemoveRange(record.Tasks);
        record.Tasks.Clear();

        var newTasks = brief.Tasks.Select((task, index) => new MeetingTaskRecord
        {
            Id = Guid.NewGuid(),
            MeetingBriefId = brief.Id,
            Position = index,
            Title = task.Title,
            Assignee = task.Assignee,
            Deadline = task.Deadline
        }).ToList();

        dbContext.MeetingTasks.AddRange(newTasks);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<MeetingBriefEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await dbContext.MeetingBriefs
            .AsNoTracking()
            .Include(x => x.Tasks.OrderBy(task => task.Position))
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        return record is null ? null : ToDomain(record);
    }

    public async Task<IReadOnlyList<MeetingBriefEntity>> GetRecentCompletedAsync(
        int limit,
        CancellationToken cancellationToken)
    {
        var records = await dbContext.MeetingBriefs
            .AsNoTracking()
            .Where(x => x.Status == BriefStatus.Completed)
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .Include(x => x.Tasks.OrderBy(task => task.Position))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return records.Select(ToDomain).ToList();
    }

    private static MeetingBriefRecord ToRecord(MeetingBriefEntity brief)
    {
        return new MeetingBriefRecord
        {
            Id = brief.Id,
            Transcript = brief.Transcript,
            Title = brief.Title,
            Summary = brief.Summary,
            Model = brief.Model,
            Status = brief.Status,
            ErrorCode = brief.ErrorCode,
            CreatedAt = brief.CreatedAt,
            CompletedAt = brief.CompletedAt,
            Tasks = brief.Tasks.Select((task, index) => new MeetingTaskRecord
            {
                Id = Guid.NewGuid(),
                MeetingBriefId = brief.Id,
                Position = index,
                Title = task.Title,
                Assignee = task.Assignee,
                Deadline = task.Deadline
            }).ToList()
        };
    }

    private static MeetingBriefEntity ToDomain(MeetingBriefRecord record)
    {
        var tasks = record.Tasks
            .OrderBy(task => task.Position)
            .Select(task => new MeetingTask(task.Title, task.Assignee, task.Deadline));

        return MeetingBriefEntity.Restore(
            record.Id,
            record.Transcript,
            record.Title,
            record.Summary,
            tasks,
            record.Model,
            record.Status,
            record.ErrorCode,
            record.CreatedAt,
            record.CompletedAt);
    }
}
