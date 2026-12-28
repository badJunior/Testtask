using MeetingBrief.Application.Abstractions;
using MeetingBrief.Application.Services;
using MeetingBrief.Infrastructure.Configuration;
using MeetingBrief.Infrastructure.Llm;
using MeetingBrief.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MeetingBrief.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = DatabaseConnectionString.Resolve(configuration);

        services.AddDbContext<MeetingBriefDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history")));

        services.AddScoped<IMeetingBriefRepository, MeetingBriefRepository>();
        services.AddScoped<MeetingBriefService>();
        services.AddSingleton(TimeProvider.System);

        services.AddOptions<LlmOptions>()
            .Bind(configuration.GetSection(LlmOptions.SectionName));
        services.AddSingleton<IValidateOptions<LlmOptions>, LlmOptionsValidator>();

        services.AddHttpClient<IMeetingSummarizer, LlmMeetingSummarizer>(client =>
        {
            // Timeouts are controlled per request via a linked CancellationTokenSource.
            client.Timeout = Timeout.InfiniteTimeSpan;
        });

        return services;
    }
}
