using System.Text.RegularExpressions;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Service
{
    /// <summary>
    /// Completion and recurrence logic. A recurring task is reset in place: completing it
    /// moves its dates to the next occurrence instead of spawning a new task.
    /// </summary>
    public partial class TaskService
    {
        // Safety net so a pathological rule can't spin forever while catching up.
        private const int MaxOccurrencesScanned = 100_000;

        private static readonly Regex CountPart = CountPartRegex();

        private static readonly Regex RulePrefix = RulePrefixRegex();

        private readonly TimeProvider _time;

        public TaskService(TimeProvider? timeProvider = null)
        {
            _time = timeProvider ?? TimeProvider.System;
        }

        /// <summary>
        /// Marks the task complete. A task without a recurrence rule (or whose rule is
        /// exhausted) becomes Done. Otherwise its dates move to the next occurrence and it
        /// goes back to ToDo. Throws, leaving the task untouched, if it can't be completed.
        /// </summary>
        public bool Complete(TaskItem task)
        {
            ArgumentNullException.ThrowIfNull(task);

            if (task.Status is StatusType.Done or StatusType.Cancelled) throw new InvalidOperationException($"Task {task.Id} is already {task.Status}.");

            var now = Now();

            // Work out the next step first, so an invalid rule fails before any mutation.
            var next = HasRecurrence(task) ? FindNext(task, now) : null;

            task.CompletionCount++;
            task.History.CompletedAt = now;
            task.History.UpdatedAt = now;

            if (next is null)
            {
                task.Status = StatusType.Done;
                return true;
            }

            // Shift Due and Scheduled by the same delta so the gap between them survives.
            var delta = next.Date - Anchor(task)!.Value;
            if (task.DueDate is { } due) task.DueDate = due + delta;
            if (task.ScheduledDate is { } scheduled) task.ScheduledDate = scheduled + delta;

            task.Recurrence = next.Recurrence;
            task.Status = StatusType.ToDo;
            // Subtasks live in other TaskItems, so resetting them is the caller's job
            // (it needs the repository).
            return false;
        }

        /// <summary>
        /// The anchor date the task would move to if completed now, or null if it has no
        /// recurrence or the rule is exhausted. Does not modify the task.
        /// </summary>
        public DateTime? NextOccurrence(TaskItem task)
        {
            ArgumentNullException.ThrowIfNull(task);
            return HasRecurrence(task) ? FindNext(task, Now())?.Date : null;
        }

        private DateTime Now() => _time.GetLocalNow().DateTime;

        private static bool HasRecurrence(TaskItem task) => !string.IsNullOrWhiteSpace(task.Recurrence);

        private static DateTime? Anchor(TaskItem task) => task.DueDate ?? task.ScheduledDate;

        private sealed record Step(DateTime Date, string Recurrence);

        private static Step? FindNext(TaskItem task, DateTime now)
        {
            var anchor = Anchor(task) ?? throw new InvalidOperationException($"Task {task.Id} is recurring but has neither a DueDate nor a ScheduledDate.");

            var rule = RulePrefix.Replace(task.Recurrence!, "").Trim();
            var pattern = ParsePattern(rule);

            // COUNT is the number of occurrences left, including the current one. The anchor
            // moves on every completion, so we track COUNT by rewriting it in the stored rule
            // and evaluate the rule itself without it.
            int? remaining = CountPart.Match(rule) is { Success: true } m ? int.Parse(m.Groups["n"].Value) : null;
            var evalPattern = remaining is null ? pattern : ParsePattern(CountPart.Replace(rule, "").Trim(';'));

            var today = now.Date;
            var fromCompletion = task.RepeatFrom == RepeatFrom.Completion;
            DateTime start, threshold;
            if (fromCompletion)
            {
                // Counted from when it was actually done.
                start = today + anchor.TimeOfDay;
                threshold = today;
            }
            else
            {
                // Counted from the schedule, but never land on or before today. A late task
                // jumps to the next future occurrence instead of replaying the ones it missed.
                start = anchor;
                threshold = anchor.Date > today ? anchor.Date : today;
            }

            var evt = new CalendarEvent
            {
                DtStart = new CalDateTime(DateTime.SpecifyKind(start, DateTimeKind.Unspecified)),
                RecurrenceRule = evalPattern,
            };

            var sinceAnchor = 0; // occurrences after the current one, including skipped ones
            var scanned = 0;
            foreach (var occurrence in evt.GetOccurrences())
            {
                if (++scanned > MaxOccurrencesScanned)
                    throw new InvalidOperationException($"Task recurrence '{task.Recurrence}' scanned more than {MaxOccurrencesScanned} occurrences without finding the next date.");

                var date = occurrence.Period.StartTime.Value;
                if (!fromCompletion && date.Date <= anchor.Date)
                    continue; // the anchor itself (DTSTART) is not "after" the current occurrence

                sinceAnchor++;
                if (date.Date <= threshold) continue; // missed occurrence: consumed, but skipped

                // Completion mode always consumes exactly the one just completed.
                var consumed = fromCompletion ? 1 : sinceAnchor;

                var newRule = rule;
                if (remaining is { } left)
                {
                    var after = left - consumed;
                    if (after < 1) return null; // COUNT used up
                    newRule = CountPart.Replace(rule, $"COUNT={after}");
                }

                return new Step(DateTime.SpecifyKind(date, anchor.Kind), newRule);
            }

            return null; // UNTIL passed
        }

        /// <summary>
        /// Checks that a rule can be used for a task. Returns null when it is fine, otherwise a
        /// message describing the problem. Never throws.
        /// </summary>
        public static string? ValidateRecurrence(string rule)
        {
            var cleaned = RulePrefix.Replace(rule, "").Trim();
            try
            {
                ParsePattern(cleaned);
            }
            catch (InvalidOperationException ex)
            {
                return ex.Message;
            }

            if (CountPart.Match(cleaned) is { Success: true } m && (!int.TryParse(m.Groups["n"].Value, out var count) || count < 1))
                return $"'{rule}': COUNT must be a whole number of at least 1.";

            return null;
        }

        private static RecurrencePattern ParsePattern(string rule)
        {
            RecurrencePattern pattern;
            try
            {
                pattern = new RecurrencePattern(rule);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"'{rule}' is not a valid recurrence rule.", ex);
            }

            if (!rule.Contains("FREQ=", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"'{rule}' is not a valid recurrence rule.");

            if (pattern.Frequency is FrequencyType.Secondly or FrequencyType.Minutely or FrequencyType.Hourly)
                throw new InvalidOperationException($"'{rule}': tasks have day-level dates, so recurrence must be DAILY or less frequent.");

            return pattern;
        }

        [GeneratedRegex(@"^\s*RRULE:", RegexOptions.IgnoreCase | RegexOptions.Compiled, "en-GB")]
        private static partial Regex RulePrefixRegex();


        [GeneratedRegex(@"(?<=^|;)COUNT=(?<n>\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled, "en-GB")]
        private static partial Regex CountPartRegex();
    }
}
