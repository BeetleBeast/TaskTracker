using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>A reminder as the API sends and receives it (the same shape in both directions).</summary>
    public class ReminderDto
    {
        [Description("How many minutes before the date to be reminded: a whole number from 0 to 525600 (one year). Required.")]
        public int? MinutesBefore { get; set; }

        [Description("The date it counts back from: Due (the dueDate, the default when left out) or Scheduled (the scheduledDate).")]
        public ReminderAnchor? Of { get; set; }
    }

    /// <summary>
    /// The rules for a task's reminders, and their conversions. Duplicates (the same minutes and the same date, with
    /// Due as the default) are merged, so the limit counts distinct reminders. The stored list is sorted by
    /// minutesBefore (smallest first), then Due before Scheduled.
    /// </summary>
    public static class ReminderMappings
    {
        public const int MaxReminders = 5;
        public const int MaxMinutesBefore = 525600;

        public static IEnumerable<ValidationResult> Validate(IReadOnlyList<ReminderDto?>? reminders, string field)
        {
            if (reminders is null) yield break;

            for (var i = 0; i < reminders.Count; i++)
            {
                var reminder = reminders[i];
                if (reminder is null)
                {
                    yield return new ValidationResult($"Reminder {i} is null.", [field]);
                    continue;
                }

                if (reminder.MinutesBefore is not { } minutes)
                    yield return new ValidationResult($"Reminder {i}: minutesBefore is required.", [field]);
                else if (minutes < 0 || minutes > MaxMinutesBefore)
                    yield return new ValidationResult($"Reminder {i}: minutesBefore must be from 0 to {MaxMinutesBefore} (one year).", [field]);

                if (reminder.Of is { } anchor && !Enum.IsDefined(anchor))
                    yield return new ValidationResult($"Reminder {i}: of must be Due or Scheduled.", [field]);
            }

            if (Merge(reminders).Count > MaxReminders)
                yield return new ValidationResult($"A task can have at most {MaxReminders} reminders.", [field]);
        }

        // Converts the request's reminders (validated by Validate first): Of defaults to Due, duplicates are merged,
        // and the result is sorted.
        public static List<Reminder> ToReminders(this IEnumerable<ReminderDto?>? dtos) =>
            dtos is null ? [] : Merge(dtos);

        public static List<ReminderDto> ToDtos(this IEnumerable<Reminder> reminders) =>
            reminders.Select(r => new ReminderDto { MinutesBefore = r.MinutesBefore, Of = r.Of }).ToList();

        /// <summary>
        /// The times the task's reminders fire, for its current dates: each reminder's date minus its minutesBefore,
        /// sorted. A reminder whose date the task doesn't have has no time, and one that would fall before the year 1
        /// has none either.
        /// </summary>
        public static List<DateTime> TimesOf(TaskItem task) =>
            task.Reminders
                .Select(r => (Date: r.Of == ReminderAnchor.Scheduled ? task.ScheduledDate : task.DueDate, r.MinutesBefore))
                .Where(x => x.Date is { } date && date >= DateTime.MinValue.AddMinutes(x.MinutesBefore))
                .Select(x => x.Date!.Value.AddMinutes(-x.MinutesBefore))
                .Order()
                .ToList();

        private static List<Reminder> Merge(IEnumerable<ReminderDto?> dtos) =>
            dtos.Where(d => d?.MinutesBefore is not null)
                .Select(d => new Reminder(d!.MinutesBefore!.Value, d.Of ?? ReminderAnchor.Due))
                .Distinct()
                .OrderBy(r => r.MinutesBefore)
                .ThenBy(r => r.Of)
                .ToList();
    }
}
