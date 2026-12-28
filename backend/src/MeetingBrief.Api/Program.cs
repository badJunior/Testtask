using MeetingBrief.Api.Handlers;
using MeetingBrief.Api.Middleware;
using MeetingBrief.Infrastructure;
using MeetingBrief.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Managed platforms (Render, Railway, Fly, Heroku) inject PORT and expect the
// container to listen on it. Locally the Docker image keeps port 8080.
var platformPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(platformPort))
{
    builder.WebHost.UseUrls($"http://+:{platformPort}");
}

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Frontend", policy =>
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod());
    });
}

var app = builder.Build();

app.UseExceptionHandler(errorApp => errorApp.Run(ApiExceptionHandler.HandleAsync));

if (allowedOrigins.Length > 0)
{
    app.UseCors("Frontend");
}

await ApplyMigrationsAsync(app);

app.MapMeetingBriefEndpoints();

app.MapGet("/health", async (MeetingBriefDbContext dbContext, CancellationToken cancellationToken) =>
{
    try
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? Results.Ok(new { status = "ok" })
            : Results.Json(new { status = "unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch
    {
        return Results.Json(new { status = "unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.WithTags("Health");

app.Run();

static async Task ApplyMigrationsAsync(WebApplication application)
{
    await using var scope = application.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<MeetingBriefDbContext>();
    await dbContext.Database.MigrateAsync();
}

/// <summary>Exposed for integration tests using WebApplicationFactory.</summary>
public partial class Program;
