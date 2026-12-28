namespace MeetingBrief.Domain;

public sealed class EmptyTranscriptException()
    : Exception("Текст встречи не должен быть пустым.");

public sealed class TranscriptTooLongException(int maxLength, int actualLength)
    : Exception($"Текст встречи содержит {actualLength} символов, допустимо не более {maxLength}.")
{
    public int MaxLength { get; } = maxLength;
    public int ActualLength { get; } = actualLength;
}

public sealed class InvalidMeetingBriefStateException(string message)
    : Exception(message);
