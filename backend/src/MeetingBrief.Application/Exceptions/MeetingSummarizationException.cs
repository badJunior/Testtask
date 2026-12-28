namespace MeetingBrief.Application.Exceptions;

/// <summary>
/// A failure that happened while talking to the language model or while
/// interpreting its response. The code is safe to expose to the client.
/// </summary>
public sealed class MeetingSummarizationException : Exception
{
    public const string UnavailableCode = "llm_unavailable";
    public const string TimeoutCode = "llm_timeout";
    public const string InvalidResponseCode = "llm_invalid_response";
    public const string UnexpectedCode = "llm_error";

    public MeetingSummarizationException(string code, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class MeetingBriefNotFoundException(Guid id)
    : Exception($"Встреча {id} не найдена.");
