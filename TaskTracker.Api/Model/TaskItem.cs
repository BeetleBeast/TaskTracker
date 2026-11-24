using System;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Model
{
    public class TaskItem
    {
        [Required]
        public required int Id { get; set; }
        [Required]
        public required string Title { get; set; }

        public string? Description { get; set; }

        public required StatusType Status { get; set; } = StatusType.Planned;

        [Range(1, 10)]
        public int? Priority { get; set; }

        public List<string> Tags { get; set; } = [];

        public int? ParentId { get; set; }

        public DateTime? DueDate { get; set; }
        public DateTime? ScheduledDate { get; set; }

        public string? Recurrence { get; set; }     // RRULE
        public RepeatFrom RepeatFrom { get; set; } = RepeatFrom.Schedule;

        public int CompletionCount { get; set; }

        public HistorModel History { get; set; } = new HistorModel();

    }
}
