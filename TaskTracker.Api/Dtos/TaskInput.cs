using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// The fields a client may set on a task, plus the rules they must satisfy. Create and
    /// update share these; the things only the server controls (Id, history, completion
    /// count) are deliberately absent.
    /// </summary>
    public abstract class TaskInput : IValidatableObject
    {
        public const int MaxTags = 20;
        public const int MaxTagLength = 50;

        [Required, StringLength(200)]
        public required string Title { get; set; }

        [StringLength(4000)]
        public string? Description { get; set; }

        [Range(1, 10)]
        public int? Priority { get; set; }

        // Nullable on purpose: with nullable reference types on, a non-nullable property
        // would make MVC treat it as required.
        public List<string>? Tags { get; set; }

        public int? ParentId { get; set; }

        public DateTime? DueDate { get; set; }
        public DateTime? ScheduledDate { get; set; }

        /// <summary>An iCalendar RRULE, e.g. FREQ=WEEKLY;BYDAY=MO</summary>
        [StringLength(500)]
        public string? Recurrence { get; set; }

        [EnumDataType(typeof(RepeatFrom))]
        public RepeatFrom RepeatFrom { get; set; } = RepeatFrom.Schedule;

        public virtual IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DueDate is { } due && ScheduledDate is { } scheduled && scheduled > due)
                yield return new ValidationResult("ScheduledDate must be on or before DueDate.", [nameof(ScheduledDate)]);

            if (!string.IsNullOrWhiteSpace(Recurrence))
            {
                if (DueDate is null && ScheduledDate is null)
                    yield return new ValidationResult("A recurring task needs a DueDate or a ScheduledDate.", [nameof(Recurrence)]);

                if (TaskService.ValidateRecurrence(Recurrence) is { } problem)
                    yield return new ValidationResult(problem, [nameof(Recurrence)]);
            }

            if (Tags is { } tags)
            {
                if (tags.Count > MaxTags)
                    yield return new ValidationResult($"A task can have at most {MaxTags} tags.", [nameof(Tags)]);

                if (tags.Any(t => string.IsNullOrWhiteSpace(t) || t.Trim().Length > MaxTagLength))
                    yield return new ValidationResult($"Tags must be non-empty and at most {MaxTagLength} characters.", [nameof(Tags)]);
            }
        }
    }
}
