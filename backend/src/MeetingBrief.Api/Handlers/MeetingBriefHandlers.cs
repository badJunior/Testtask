using MeetingBrief.Api.Contracts;
using MeetingBrief.Application.Models;
using MeetingBrief.Application.Services;

namespace MeetingBrief.Api.Handlers;

/// <summary>
/// HTTP handlers for meeting briefs. This layer only translates HTTP requests
/// into application service calls and back; no business logic lives here.
/// </summary>
public static class MeetingBriefHandlers
{
    public static IEndpointRouteBuilder MapMeetingBriefEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/meetings")
            .WithTags("Meeting briefs");

        group.MapPost("/", ProcessAsync)
            .WithName("ProcessMeeting")
            .WithSummary("Собрать резюме и задачи из расшифровки встречи")
            .Produces<MeetingBriefResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        group.MapGet("/", GetRecentAsync)
            .WithName("GetRecentMeetings")
            .WithSummary("Последние успешно обработанные встречи")
            .Produces<MeetingBriefListResponse>();

        group.MapGet("/{id:guid}", GetByIdAsync)
            .WithName("GetMeetingById")
            .WithSummary("Одна встреча со списком задач")
            .Produces<MeetingBriefResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<IResult> ProcessAsync(
        ProcessMeetingRequest request,
        MeetingBriefService service,
        CancellationToken cancellationToken)
    {
        var result = await service.ProcessAsync(
            new ProcessMeetingCommand(request.Transcript),
            cancellationToken);

        return Results.Created($"/api/meetings/{result.Id}", MeetingBriefResponse.From(result));
    }

    private static async Task<IResult> GetRecentAsync(
        int? limit,
        MeetingBriefService service,
        CancellationToken cancellationToken)
    {
        var items = await service.GetRecentAsync(limit ?? 6, cancellationToken);
        var response = new MeetingBriefListResponse(items.Select(MeetingBriefListItemResponse.From).ToList());
        return Results.Ok(response);
    }

    private static async Task<IResult> GetByIdAsync(
        Guid id,
        MeetingBriefService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByIdAsync(id, cancellationToken);
        return Results.Ok(MeetingBriefResponse.From(result));
    }
}
