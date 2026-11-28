using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos
{
    [Description("Where to put a task among its siblings: first or last.")]
    public enum MovePosition
    {
        First = 0,
        Last = 1,
    }

    /// <summary>
    /// Where a task goes among its siblings (POST /api/tasks/{id}/move): exactly one of before, after
    /// or position. An empty body, or {}, means last.
    /// </summary>
    public class MoveTaskRequest : IValidatableObject
    {
        [Description("Id of a sibling (a task with the same parentId) to put the task directly before.")]
        public int? Before { get; set; }

        [Description("Id of a sibling (a task with the same parentId) to put the task directly after.")]
        public int? After { get; set; }

        [Description("first or last: the start or the end of the sibling list.")]
        public MovePosition? Position { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var given = new[]
            {
                Before is null ? null : nameof(Before),
                After is null ? null : nameof(After),
                Position is null ? null : nameof(Position),
            }.OfType<string>().ToArray();

            if (given.Length > 1)
                yield return new ValidationResult("Send only one of before, after or position.", given);
        }
    }
}
