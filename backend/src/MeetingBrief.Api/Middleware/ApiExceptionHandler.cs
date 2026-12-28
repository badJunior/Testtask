using MeetingBrief.Application.Exceptions;
using MeetingBrief.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace MeetingBrief.Api.Middleware;

/// <summary>
/// Converts domain and application exceptions into RFC 7807 responses with a
/// stable machine-readable "code" extension that the frontend maps to a
/// user-facing message.
/// </summary>
public static class ApiExceptionHandler
{
    public static async Task HandleAsync(HttpContext context)
    {
        var exception = context.Features
            .Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;

        if (exception is null || context.Response.HasStarted)
        {
            return;
        }

        var (status, code, message) = Map(exception);
        var logger = context.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("MeetingBrief.Api.ExceptionHandler");

        if (code.StartsWith("llm_", StringComparison.Ordinal))
        {
            // Upstream model outages and malformed answers are expected operational
            // events, not application bugs, so they are logged without a stack trace.
            logger.LogWarning("LLM request failed with {Code}: {Message}", code, exception.Message);
        }
        else if (status >= 500)
        {
            logger.LogError(exception, "Unhandled API error {Code}", code);
        }
        else
        {
            logger.LogWarning("API request failed with {Code}: {Message}", code, exception.Message);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = ReasonPhrases.GetReasonPhrase(status),
            Detail = message,
            Type = $"https://httpstatuses.io/{status}"
        };
        problem.Extensions["code"] = code;

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(problem);
    }

    public static (int Status, string Code, string Message) Map(Exception exception)
    {
        return exception switch
        {
            EmptyTranscriptException => (
                StatusCodes.Status400BadRequest,
                "empty_transcript",
                "Добавьте текст встречи: поле не должно быть пустым."),

            TranscriptTooLongException => (
                StatusCodes.Status400BadRequest,
                "transcript_too_long",
                $"Текст встречи длиннее {TranscriptRules.MaxLength:N0} символов. Сократите расшифровку и попробуйте снова."),

            MeetingBriefNotFoundException => (
                StatusCodes.Status404NotFound,
                "meeting_not_found",
                "Эта встреча не найдена. Возможно, она была удалена или ещё обрабатывается."),

            MeetingSummarizationException { Code: MeetingSummarizationException.TimeoutCode } => (
                StatusCodes.Status504GatewayTimeout,
                "llm_timeout",
                "Языковая модель отвечает слишком долго. Попробуйте повторить запрос."),

            MeetingSummarizationException { Code: MeetingSummarizationException.InvalidResponseCode } => (
                StatusCodes.Status502BadGateway,
                "llm_invalid_response",
                "Не удалось разобрать ответ языковой модели. Попробуйте повторить запрос."),

            MeetingSummarizationException => (
                StatusCodes.Status502BadGateway,
                "llm_unavailable",
                "Сервис обработки временно недоступен. Попробуйте повторить запрос чуть позже."),

            BadHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "bad_request",
                "Некорректный запрос. Проверьте формат отправленных данных."),

            _ => (
                StatusCodes.Status500InternalServerError,
                "internal_error",
                "На сервере произошла ошибка. Попробуйте повторить запрос.")
        };
    }
}
