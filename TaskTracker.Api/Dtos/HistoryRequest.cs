using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// The body of PUT /api/tasks/{id}/history: corrects when a task was created and when it was last
    /// completed. It works like a merge patch of the two fields: a field left out keeps its value, null
    /// clears it (only completedAt can be cleared), a value replaces it.
    /// </summary>
    /// <remarks>
    /// "Left out" and "null" both arrive as a null property, so, as in <see cref="TaskPatchRequest"/>,
    /// each setter records that it was called. The rules (createdAt not cleared, completedAt only on a
    /// completed task, createdAt &lt;= completedAt &lt;= now) are checked by TaskWorkflow, which knows the task
    /// and the clock.
    /// </remarks>
    public sealed class HistoryRequest
    {
        private readonly HashSet<string> _set = new(StringComparer.Ordinal);

        private DateTime? _createdAt;
        private DateTime? _completedAt;

        [Description("When the task was created, a wall-clock time without a timezone offset, e.g. 2025-03-01T09:00:00. Left out, it stays as it is; it can't be null. Must not be in the future or after completedAt.")]
        public DateTime? CreatedAt { get => _createdAt; set => Set(ref _createdAt, value); }

        [Description("When the task was last completed, in the same format. Left out, it stays as it is; null clears it. A value is only allowed on a task that has been completed (completionCount above 0, or Done). Must not be in the future. Changing it does not add, change or remove entries in the completion log.")]
        public DateTime? CompletedAt { get => _completedAt; set => Set(ref _completedAt, value); }

        /// <summary>Whether the field (a property name, e.g. nameof(CreatedAt)) was in the body, as a value or as null.</summary>
        public bool IsSet(string property) => _set.Contains(property);

        private void Set<T>(ref T field, T value, [CallerMemberName] string property = "")
        {
            field = value;
            _set.Add(property);
        }
    }
}
