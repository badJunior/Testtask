namespace MeetingBrief.Domain;

/// <summary>
/// Business rules for the meeting transcript. They are enforced on the server
/// even though the client validates the field as well.
/// </summary>
public static class TranscriptRules
{
    public const int MaxLength = 30_000;

    public static string Normalize(string? rawTranscript)
    {
        if (string.IsNullOrWhiteSpace(rawTranscript))
        {
            throw new EmptyTranscriptException();
        }

        var transcript = rawTranscript.Trim();
        if (transcript.Length > MaxLength)
        {
            throw new TranscriptTooLongException(MaxLength, transcript.Length);
        }

        return transcript;
    }
}
