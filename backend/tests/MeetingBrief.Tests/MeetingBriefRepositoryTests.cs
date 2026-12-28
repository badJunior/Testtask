using MeetingBrief.Domain;
using MeetingBrief.Infrastructure.Persistence;
using MeetingBriefEntity = MeetingBrief.Domain.MeetingBrief;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MeetingBrief.Tests;

/// <summary>
/// Relational checks for the EF Core repository. SQLite in-memory is used
/// instead of PostgreSQL so the regular test run needs no external database;
/// it still enforces affected-row checks, which catches the classic
/// "new child row was treated as UPDATE" bug.
/// </summary>
public sealed class MeetingBriefRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 5, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private MeetingBriefDbContext _dbContext = null!;
    private MeetingBriefRepository _repository = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<MeetingBriefDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new MeetingBriefDbContext(options);
        await _dbContext.Database.EnsureCreatedAsync();
        _repository = new MeetingBriefRepository(_dbContext);
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task AddThenUpdate_InsertsTasksAndPersistsCompletedBrief()
    {
        var brief = MeetingBriefEntity.Start("Текст встречи", Start);
        await _repository.AddAsync(brief, CancellationToken.None);

        brief.Complete(
            "Команда договорилась выпустить первую версию в пятницу.",
            [
                new MeetingTask("Подготовить макет", "Аня", "к четвергу"),
                new MeetingTask("Проверить форму", "Борис", null)
            ],
            "deepseek-chat",
            Start.AddSeconds(5));

        await _repository.UpdateAsync(brief, CancellationToken.None);
        _dbContext.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(brief.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(BriefStatus.Completed, loaded.Status);
        Assert.Equal("deepseek-chat", loaded.Model);
        Assert.Equal(5000, loaded.DurationMs);
        Assert.Collection(
            loaded.Tasks,
            task =>
            {
                Assert.Equal("Подготовить макет", task.Title);
                Assert.Equal("Аня", task.Assignee);
                Assert.Equal("к четвергу", task.Deadline);
            },
            task =>
            {
                Assert.Equal("Проверить форму", task.Title);
                Assert.Equal("Борис", task.Assignee);
                Assert.Null(task.Deadline);
            });

        var storedTaskCount = await _dbContext.MeetingTasks.AsNoTracking().CountAsync();
        Assert.Equal(2, storedTaskCount);
    }

    [Fact]
    public async Task Update_WhenBriefFailed_PersistsFailedStatusWithoutTasks()
    {
        var brief = MeetingBriefEntity.Start("Текст встречи", Start);
        await _repository.AddAsync(brief, CancellationToken.None);

        brief.Fail("llm_timeout", Start.AddSeconds(60));
        await _repository.UpdateAsync(brief, CancellationToken.None);
        _dbContext.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(brief.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(BriefStatus.Failed, loaded.Status);
        Assert.Equal("llm_timeout", loaded.ErrorCode);
        Assert.Empty(loaded.Tasks);
    }
}
