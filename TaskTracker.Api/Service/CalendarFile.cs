using System.ComponentModel;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Service
{
    [Description("Which of a task's dates go in a calendar: Both, Due or Scheduled.")]
    public enum CalendarDates
    {
        Both,
        Due,
        Scheduled,
    }

    /// <summary>Writes tasks' dates as an iCalendar file: one event per date.</summary>
    public static class CalendarFile
    {
        private static readonly TimeSpan TimedLength = TimeSpan.FromMinutes(30);

        /// <summary>
        /// The calendar of the tasks' dates. A due date is the event "Due: title", a scheduled date the event "title".
        /// Times are wall-clock values like the tasks' own, without a time zone. A repeating task shows its current
        /// occurrence only.
        /// </summary>
        public static string Write(IEnumerable<TaskItem> tasks, CalendarDates dates, DateTime utcNow)
        {
            var calendar = new Ical.Net.Calendar { ProductId = "-//TaskTracker//Calendar//EN" };

            foreach (var task in tasks)
            {
                if (dates != CalendarDates.Scheduled && task.DueDate is { } due)
                    calendar.Events.Add(Event(task, due, "due", $"Due: {task.Title}", utcNow));
                if (dates != CalendarDates.Due && task.ScheduledDate is { } scheduled)
                    calendar.Events.Add(Event(task, scheduled, "scheduled", task.Title, utcNow));
            }

            return new CalendarSerializer().SerializeToString(calendar)!;
        }

        private static CalendarEvent Event(TaskItem task, DateTime date, string kind, string summary, DateTime utcNow)
        {
            var entry = new CalendarEvent
            {
                // The same for the same task and date on every read, so a calendar updates it instead of adding one.
                Uid = $"task-{task.Id}-{kind}@tasktracker",
                DtStamp = new CalDateTime(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc)),
                Summary = summary,
                Description = task.Description,
                Location = task.Location,
            };

            if (task is { Latitude: { } latitude, Longitude: { } longitude })
                entry.GeographicLocation = new GeographicLocation((double)latitude, (double)longitude);

            // 00:00 means only the day matters, and 23:59 is the end of it (as the web app sends it): all day.
            // The very last days of the calendar get no end, which could not be written.
            var allDay = date.TimeOfDay == TimeSpan.Zero || date is { Hour: 23, Minute: 59 };
            var endFits = date < DateTime.MaxValue.AddDays(-1);
            if (allDay)
            {
                var day = DateOnly.FromDateTime(date);
                entry.Start = new CalDateTime(day);
                if (endFits) entry.End = new CalDateTime(day.AddDays(1));
            }
            else
            {
                var start = DateTime.SpecifyKind(date, DateTimeKind.Unspecified);
                entry.Start = new CalDateTime(start);
                if (endFits) entry.End = new CalDateTime(start + TimedLength);
            }

            return entry;
        }
    }
}
