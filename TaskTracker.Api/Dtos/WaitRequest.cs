using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// The optional body of POST /api/tasks/{id}/wait. It works like a merge patch of the two wait
    /// fields: a field left out keeps its current value, null clears it, a value replaces it. A task
    /// that isn't Waiting yet has no wait, so for it "left out" and null are the same. Sending no body
    /// at all, or an empty one, is the same as sending {}.
    /// </summary>
    /// <remarks>
    /// "Left out" and "null" both arrive as a null property, so, as in <see cref="TaskPatchRequest"/>,
    /// each setter records that it was called. The 200-character limit is checked by TaskWorkflow after
    /// trimming, so surrounding spaces don't count against it.
    /// </remarks>
    public sealed class WaitRequest
    {
        private readonly HashSet<string> _set = new(StringComparer.Ordinal);

        private string? _waitingOn;
        private DateTime? _followUpDate;

        [Description("Who or what the task is waiting on, e.g. a client's reply or a delivery. Up to 200 characters; leading and trailing spaces are removed, and blank text counts as none. null clears it; left out, a task that is already Waiting keeps its current value.")]
        public string? WaitingOn { get => _waitingOn; set => Set(ref _waitingOn, value); }

        [Description("When to chase it up, without a timezone offset, e.g. 2026-12-01T09:00:00 (a wall-clock time, like dueDate). null clears it; left out, a task that is already Waiting keeps its current value.")]
        public DateTime? FollowUpDate { get => _followUpDate; set => Set(ref _followUpDate, value); }

        /// <summary>Whether the field (a property name, e.g. nameof(WaitingOn)) was in the body, as a value or as null.</summary>
        public bool IsSet(string property) => _set.Contains(property);

        private void Set<T>(ref T field, T value, [CallerMemberName] string property = "")
        {
            field = value;
            _set.Add(property);
        }

        /// <summary>Lays the fields that were sent over <paramref name="target"/>, cleaned as they are stored.</summary>
        public void ApplyTo(UpdateTaskRequest target)
        {
            ArgumentNullException.ThrowIfNull(target);

            if (IsSet(nameof(WaitingOn))) target.WaitingOn = TaskMappings.CleanWaitingOn(WaitingOn);
            if (IsSet(nameof(FollowUpDate))) target.FollowUpDate = TaskMappings.AsFloating(FollowUpDate);
        }
    }
}
