using Microsoft.EntityFrameworkCore;

namespace MeetingBrief.Infrastructure.Persistence;

public sealed class MeetingBriefDbContext(DbContextOptions<MeetingBriefDbContext> options)
    : DbContext(options)
{
    public DbSet<MeetingBriefRecord> MeetingBriefs => Set<MeetingBriefRecord>();

    public DbSet<MeetingTaskRecord> MeetingTasks => Set<MeetingTaskRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var brief = modelBuilder.Entity<MeetingBriefRecord>();
        brief.ToTable("meeting_briefs");
        brief.HasKey(x => x.Id);
        brief.Property(x => x.Id).HasColumnName("id");
        brief.Property(x => x.Transcript).HasColumnName("transcript").IsRequired();
        brief.Property(x => x.Title).HasColumnName("title").HasMaxLength(160).IsRequired();
        brief.Property(x => x.Summary).HasColumnName("summary").IsRequired();
        brief.Property(x => x.Model).HasColumnName("model").HasMaxLength(120).IsRequired();
        brief.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
        brief.Property(x => x.ErrorCode).HasColumnName("error_code").HasMaxLength(64);
        brief.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        brief.Property(x => x.CompletedAt).HasColumnName("completed_at");

        brief.HasIndex(x => new { x.Status, x.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_meeting_briefs_status_created_at");

        brief.HasMany(x => x.Tasks)
            .WithOne()
            .HasForeignKey(x => x.MeetingBriefId)
            .OnDelete(DeleteBehavior.Cascade);

        var task = modelBuilder.Entity<MeetingTaskRecord>();
        task.ToTable("meeting_tasks");
        task.HasKey(x => x.Id);
        task.Property(x => x.Id).HasColumnName("id");
        task.Property(x => x.MeetingBriefId).HasColumnName("meeting_brief_id").IsRequired();
        task.Property(x => x.Position).HasColumnName("position").IsRequired();
        task.Property(x => x.Title).HasColumnName("title").HasMaxLength(500).IsRequired();
        task.Property(x => x.Assignee).HasColumnName("assignee").HasMaxLength(200);
        task.Property(x => x.Deadline).HasColumnName("deadline").HasMaxLength(200);

        task.HasIndex(x => new { x.MeetingBriefId, x.Position })
            .HasDatabaseName("ix_meeting_tasks_brief_position");
    }
}
