using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// The body of POST /api/tasks/{id}/copy: where the copy of a task (a template: any ordinary task tree) goes and
    /// how its dates move. Every field is optional, and the body can be left out altogether.
    /// </summary>
    public class CopyTaskRequest : IValidatableObject
    {
        /// <summary>The most tasks one copy may create, counting the root and the subtasks at every level.</summary>
        public const int MaxTasks = 1000;

        [Description("The title of the copy of the task itself (its subtasks keep theirs). Optional, up to 200 characters; left out, the copy has the template's title.")]
        [StringLength(200)]
        public string? Title { get; set; }

        [Description("Id of an existing task to put the copy under, as its last subtask. Leave out for a top-level copy, which goes last in the top-level list. It must be a valid parent for an open task: not Done, and not under a Done task (a 400 otherwise).")]
        public int? ParentId { get; set; }

        [Description("Id of an existing milestone to aim every copied task at, e.g. the release the checklist is for. Optional; left out, each copy keeps the milestone of the task it was copied from. Unless anchorDate is given, the milestone's targetDate is the new anchor the dates are moved to, so a milestone without a targetDate is a 400 when the template has dates to move.")]
        public int? MilestoneId { get; set; }

        [Description("The date the template's anchor moves to, a wall-clock time like dueDate (no timezone offset). The anchor is the template task's milestone targetDate, or else its dueDate, or else its scheduledDate; every dueDate and scheduledDate in the copy moves by the same amount, so the gaps between them stay. Takes precedence over the targetDate of milestoneId. Leave both out to copy the dates as they are. A 400 when the template has no anchor.")]
        public DateTime? AnchorDate { get; set; }

        [Description("Ids of existing groups to put the copy of the task itself in, replacing the groups the template task is directly in (up to 20; an empty list puts it in none). Left out, it keeps them. Its subtasks inherit the groups as any subtask does; they keep the groups they are directly in.")]
        public List<int>? GroupIds { get; set; }

        [Description("true (the default): copy the whole tree of subtasks. false: copy the task alone.")]
        public bool IncludeSubtasks { get; set; } = true;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Title is not null && string.IsNullOrWhiteSpace(Title))
                yield return new ValidationResult("Title can't be blank: leave it out to keep the template's title.", [nameof(Title)]);

            if (GroupIds is { } groupIds && TaskInput.TooManyGroups(groupIds.Distinct().Count()) is { } problem)
                yield return new ValidationResult(problem, [nameof(GroupIds)]);
        }
    }
}
