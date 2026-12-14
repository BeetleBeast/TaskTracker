namespace TaskTracker.Api.Service;

/// <summary>What kind of problem stopped an operation. The controllers turn each into an HTTP status.</summary>
public enum ProblemKind
{
    /// <summary>The thing the operation was about does not exist (404).</summary>
    NotFound,

    /// <summary>The request itself is wrong; <see cref="ServiceProblem.Errors"/> lists each problem by field (400).</summary>
    Validation,

    /// <summary>The request is well formed but clashes with the current state (409).</summary>
    Conflict,

    /// <summary>An If-Match precondition no longer holds: the thing changed since the caller read it (412).</summary>
    PreconditionFailed,

    /// <summary>The caller may see the thing but not do this to it (403).</summary>
    Forbidden,
}

/// <summary>Why an operation did not happen. Nothing has been saved when one is returned.</summary>
public sealed record ServiceProblem
{
    private static readonly IReadOnlyDictionary<string, string[]> NoErrors = new Dictionary<string, string[]>();

    private ServiceProblem(ProblemKind kind, string? title, string? detail, IReadOnlyDictionary<string, string[]> errors)
    {
        Kind = kind;
        Title = title;
        Detail = detail;
        Errors = errors;
    }

    public ProblemKind Kind { get; }

    /// <summary>Short summary of a conflict, e.g. "Task is Done".</summary>
    public string? Title { get; }

    /// <summary>What to do about a conflict.</summary>
    public string? Detail { get; }

    /// <summary>For a validation problem: the messages for each field, in the order they were found. A conflict may list them too.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public static ServiceProblem NotFound() => new(ProblemKind.NotFound, null, null, NoErrors);

    public static ServiceProblem Forbidden(string detail) => new(ProblemKind.Forbidden, "Not allowed", detail, NoErrors);

    public static ServiceProblem Conflict(string title, string detail) => new(ProblemKind.Conflict, title, detail, NoErrors);

    /// <summary>
    /// A conflict that also says what clashed, by key (e.g. each refused task id and why). The answer carries
    /// them as an <c>errors</c> extension, shaped like the one a 400 has.
    /// </summary>
    public static ServiceProblem Conflict(string title, string detail, IReadOnlyDictionary<string, string[]> errors) =>
        new(ProblemKind.Conflict, title, detail, errors);

    /// <summary>The caller's If-Match version is stale, or went stale while the change was being saved.</summary>
    public static ServiceProblem PreconditionFailed(string what) => new(
        ProblemKind.PreconditionFailed,
        $"{what} has changed",
        $"The If-Match header does not match the {what.ToLowerInvariant()}'s current version, so nothing was saved. Fetch it again, reapply your change and send the new ETag.",
        NoErrors);

    /// <summary>A racing request changed or deleted the thing while this one was being saved (no If-Match was sent).</summary>
    public static ServiceProblem ChangedMeanwhile(string what) => Conflict(
        $"{what} was changed by another request",
        $"Another request changed or deleted the {what.ToLowerInvariant()} while this one was being handled, so nothing was saved. Fetch it again and retry.");

    public static ServiceProblem Validation(IReadOnlyDictionary<string, string[]> errors) =>
        new(ProblemKind.Validation, null, null, errors);

    public static ServiceProblem Validation(string field, string message) =>
        Validation(new Dictionary<string, string[]> { [field] = [message] });
}

/// <summary>Collects validation messages by field while checking a request.</summary>
public sealed class ValidationErrors
{
    // Keeps the order fields were first reported in, so responses list them the same way every time.
    private readonly List<KeyValuePair<string, List<string>>> fields = [];

    // Where each field is in `fields`, so adding to a field is a lookup, not a search (an import of a thousand
    // tasks can report thousands of fields).
    private readonly Dictionary<string, List<string>> byField = new(StringComparer.Ordinal);

    public bool IsEmpty => fields.Count == 0;

    /// <summary>Every message, in the order the fields were first reported.</summary>
    public IEnumerable<string> Messages => fields.SelectMany(f => f.Value);

    public void Add(string field, string message)
    {
        if (byField.TryGetValue(field, out var messages))
        {
            messages.Add(message);
            return;
        }

        messages = [message];
        byField[field] = messages;
        fields.Add(new(field, messages));
    }

    public ServiceProblem ToProblem() =>
        ServiceProblem.Validation(fields.ToDictionary(f => f.Key, f => f.Value.ToArray()));
}

/// <summary>Either the value an operation produced or the <see cref="ServiceProblem"/> that stopped it.</summary>
public readonly struct ServiceResult<T>
{
    private ServiceResult(T? value, ServiceProblem? problem)
    {
        Value = value;
        Problem = problem;
    }

    public T? Value { get; }

    public ServiceProblem? Problem { get; }

    public bool Succeeded => Problem is null;

    public static ServiceResult<T> Success(T value) => new(value, null);

    public static implicit operator ServiceResult<T>(T value) => Success(value);

    public static implicit operator ServiceResult<T>(ServiceProblem problem) => new(default, problem);
}

/// <summary>The outcome of an operation that produces no value: success, or the problem that stopped it.</summary>
public readonly struct ServiceResult
{
    private ServiceResult(ServiceProblem? problem) => Problem = problem;

    public ServiceProblem? Problem { get; }

    public bool Succeeded => Problem is null;

    public static ServiceResult Success() => new(null);

    public static implicit operator ServiceResult(ServiceProblem problem) => new(problem);
}
