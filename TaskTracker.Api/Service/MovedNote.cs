namespace TaskTracker.Api.Service;

/// <summary>
/// The Log note a task gets when reaching a milestone moves it on. It is the one stored text that names something on the
/// writer's behalf, so whoever may not see the milestone is shown it without the name.
/// </summary>
public static class MovedNote
{
    public const string Unnamed = "Moved from its milestone when it was reached.";

    private const string Start = "Moved from milestone '";
    private const string End = "' when it was reached.";

    public static string For(string milestone) => Start + milestone + End;

    /// <summary>The milestone such a note names, or null for any other text.</summary>
    public static string? NameIn(string body) =>
        body.Length >= Start.Length + End.Length
        && body.StartsWith(Start, StringComparison.Ordinal)
        && body.EndsWith(End, StringComparison.Ordinal)
            ? body[Start.Length..^End.Length]
            : null;
}
