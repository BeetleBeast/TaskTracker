using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Microsoft.Extensions.Options;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Service
{
    /// <summary>Thrown by <see cref="TaskService.Skip"/> when skipping would finish the series but that isn't allowed.</summary>
    public sealed class LastOccurrenceException(int taskId)
        : InvalidOperationException($"Skipping task {taskId} now would end its series and make it Done.");

    /// <summary>
    /// Completion and recurrence logic. A recurring task is reset in place: completing (or
    /// skipping) it moves its dates to the next occurrence instead of spawning a new task.
    /// </summary>
    public partial class TaskService
    {
        // How often the scan loop checks the clock and the cancellation token.
        private const int ScanCheckInterval = 256;

        private static readonly Regex CountPart = CountPartRegex();

        private static readonly Regex RulePrefix = RulePrefixRegex();

        private static readonly Regex UntilPart = UntilPartRegex();

        private readonly TimeProvider _time;
        private readonly RecurrenceOptions _limits;

        /// <param name="timeProvider">The clock; defaults to the system clock.</param>
        /// <param name="options">
        /// Safety limits so a pathological rule can't spin while catching up. The defaults are sized so an
        /// every-minute task can be left untouched for just under two years (about a second of scanning) and
        /// still be completed; see <see cref="RecurrenceOptions"/>.
        /// </param>
        public TaskService(TimeProvider? timeProvider = null, IOptions<RecurrenceOptions>? options = null)
        {
            _time = timeProvider ?? TimeProvider.System;
            _limits = options?.Value ?? new RecurrenceOptions();
        }

        /// <summary>
        /// Marks the task complete, from any open status. A task without a recurrence rule (or whose rule is
        /// exhausted) becomes Done. Otherwise its dates move to the next occurrence and it
        /// goes back to ToDo. Either way a Waiting task's wait is cleared. Throws, leaving the task untouched, if it can't be completed.
        /// </summary>
        public bool Complete(TaskItem task, CancellationToken cancellationToken = default) =>
            Advance(task, skipped: false, cancellationToken);

        /// <summary>
        /// Skips the current occurrence of a recurring task: it moves on exactly as <see cref="Complete"/>
        /// would (and becomes Done when the rule is exhausted), but CompletionCount and CompletedAt stay as
        /// they are, since nothing was completed. Throws, leaving the task untouched, for a task without a
        /// recurrence rule or one that can't be completed. With <paramref name="mayFinish"/> false, a skip
        /// of the last occurrence throws <see cref="LastOccurrenceException"/> instead, also leaving the task untouched.
        /// </summary>
        public bool Skip(TaskItem task, CancellationToken cancellationToken = default, bool mayFinish = true)
        {
            ArgumentNullException.ThrowIfNull(task);

            if (!HasRecurrence(task))
                throw new InvalidOperationException($"Task {task.Id} does not repeat, so there is no occurrence to skip.");

            return Advance(task, skipped: true, cancellationToken, mayFinish);
        }

        // Complete and Skip: the same move to the next occurrence, only Complete counts it.
        private bool Advance(TaskItem task, bool skipped, CancellationToken cancellationToken, bool mayFinish = true)
        {
            ArgumentNullException.ThrowIfNull(task);

            if (task.Status is StatusType.Done or StatusType.Cancelled) throw new InvalidOperationException($"Task {task.Id} is already {task.Status}.");

            var now = Now();

            // Work out the next step first, so an invalid rule fails before any mutation.
            var next = HasRecurrence(task) ? FindNext(task, now, skipped, cancellationToken) : null;

            if (next is null && !mayFinish)
                throw new LastOccurrenceException(task.Id);

            if (!skipped)
            {
                task.CompletionCount++;
                task.History.CompletedAt = now;
            }
            task.History.UpdatedAt = now;

            // Whichever way it goes (Done, or ToDo for the next occurrence), a wait is over.
            task.ClearWait();

            if (next is null)
            {
                task.Status = StatusType.Done;
                return true;
            }

            // Shift Due and Scheduled by the same delta so the gap between them survives.
            var delta = next.Date - Anchor(task)!.Value;
            if (task.DueDate is { } due) task.DueDate = due + delta;
            if (task.ScheduledDate is { } scheduled) task.ScheduledDate = scheduled + delta;
            // A task planned after its deadline is planned late once; the next occurrence starts on its due day.
            if (task.DueDate is { } newDue && task.ScheduledDate > newDue) task.ScheduledDate = newDue.Date;

            task.Recurrence = next.Recurrence;
            // Each occurrence starts its progress over, when there is a target to measure it against. The target
            // and the unit are kept. Without a target the progress is just a counter, and it keeps counting.
            if (task.ProgressTarget is not null) task.Progress = 0;
            task.Status = StatusType.ToDo;
            // Subtasks live in other TaskItems, so resetting them is the caller's job
            // (it needs the repository).
            return false;
        }

        /// <summary>
        /// The anchor date the task would move to if completed now, or null if it has no
        /// recurrence or the rule is exhausted. Does not modify the task.
        /// </summary>
        public DateTime? NextOccurrence(TaskItem task, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(task);
            return HasRecurrence(task) ? FindNext(task, Now(), skipped: false, cancellationToken)?.Date : null;
        }

        private DateTime Now() => _time.GetLocalNow().DateTime;

        private static DateTime TruncateToMinute(DateTime value) => new(value.Ticks - value.Ticks % TimeSpan.TicksPerMinute, value.Kind);

        private static bool HasRecurrence(TaskItem task) => !string.IsNullOrWhiteSpace(task.Recurrence);

        private static DateTime? Anchor(TaskItem task) => task.DueDate ?? task.ScheduledDate;

        private sealed record Step(DateTime Date, string Recurrence);

        // Rules at least DAILY compare whole days: a late task jumps to the next day that is
        // after today. Rules that repeat within a day (HOURLY, MINUTELY) compare exact times, so
        // a late task jumps to the next occurrence after now.
        private static bool IsSubDaily(RecurrencePattern pattern) =>
            pattern.Frequency is FrequencyType.Minutely or FrequencyType.Hourly;

        private Step? FindNext(TaskItem task, DateTime now, bool skipped, CancellationToken cancellationToken)
        {
            var anchor = Anchor(task) ?? throw new InvalidOperationException($"Task {task.Id} is recurring but has neither a DueDate nor a ScheduledDate.");

            var rule = RulePrefix.Replace(task.Recurrence!, "").Trim();
            var pattern = ParsePattern(rule);

            // COUNT is the number of occurrences left, including the current one. The anchor
            // moves on every completion, so we track COUNT by rewriting it in the stored rule
            // and evaluate the rule itself without it.
            int? remaining = CountPart.Match(rule) is { Success: true } m ? int.Parse(m.Groups["n"].Value) : null;
            var evalPattern = remaining is null ? pattern : ParsePattern(CountPart.Replace(rule, "").Trim(';'));

            var subDaily = IsSubDaily(pattern);
            var fromCompletion = task.RepeatFrom == RepeatFrom.Completion;
            DateTime start, threshold;
            if (fromCompletion)
            {
                // Counted from when it was actually done. Sub-daily rules count from the
                // minute it was done; longer ones keep the task's usual time of day.
                // A skip wasn't done at all: it gives up the current occurrence, so it counts
                // from that occurrence when skipped early (never moving the date back or
                // leaving it in place), and from now when skipped late, like a completion.
                var basis = skipped && anchor > now ? anchor : now;
                start = subDaily ? TruncateToMinute(basis) : basis.Date + anchor.TimeOfDay;
                threshold = subDaily ? start : basis;
            }
            else
            {
                // Counted from the schedule, but never land on or before now (or today, for
                // day-level rules). A late task jumps to the next future occurrence instead of
                // replaying the ones it missed.
                start = anchor;
                threshold = anchor > now ? anchor : now;
            }

            // True when `date` is not after `limit`, at the precision the rule works in.
            bool NotAfter(DateTime date, DateTime limit) => subDaily ? date <= limit : date.Date <= limit.Date;

            var evt = new CalendarEvent
            {
                DtStart = new CalDateTime(DateTime.SpecifyKind(start, DateTimeKind.Unspecified)),
                RecurrenceRule = evalPattern,
            };

            var sinceAnchor = 0; // occurrences after the current one, including skipped ones
            var scanned = 0;
            var started = Stopwatch.GetTimestamp();
            foreach (var occurrence in evt.GetOccurrences())
            {
                if (++scanned > _limits.MaxOccurrencesScanned)
                    throw new InvalidOperationException($"Task recurrence '{task.Recurrence}' scanned more than {_limits.MaxOccurrencesScanned} occurrences without finding the next date.");

                // A request must not run unbounded: stop when the caller went away or the time budget is spent.
                if (scanned % ScanCheckInterval == 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (_limits.ScanTimeBudgetMs > 0 && Stopwatch.GetElapsedTime(started).TotalMilliseconds > _limits.ScanTimeBudgetMs)
                        throw new InvalidOperationException($"Task recurrence '{task.Recurrence}' took longer than {_limits.ScanTimeBudgetMs} ms to find the next date.");
                }

                var date = occurrence.Period.StartTime.Value;
                if (!fromCompletion && NotAfter(date, anchor))
                    continue; // the anchor itself (DTSTART) is not "after" the current occurrence

                sinceAnchor++;
                if (NotAfter(date, threshold)) continue; // missed occurrence: consumed, but skipped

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

        /// <summary>
        /// The rule with its UNTIL moved by <paramref name="delta"/>, for a task whose dates move by the same amount (a copy),
        /// so the series ends the same distance after its dates as it did. The rule is otherwise kept as it is, the
        /// "RRULE:" prefix and COUNT included (COUNT counts occurrences, which a move of the dates does not change). The
        /// UNTIL keeps its format: <c>yyyyMMddTHHmmss</c>, with its <c>Z</c> if it had one, moves by exactly the delta. A
        /// date-only <c>yyyyMMdd</c> UNTIL lasts to the end of that day, so the end of the day moves by the delta and the
        /// new UNTIL is the day that lands on (a whole number of days when the delta is one, and never before the moved
        /// dates, whatever the time of day). Returns null when the new UNTIL is outside the dates a DateTime holds.
        /// A rule without UNTIL is returned as it is.
        /// </summary>
        public static string? ShiftUntil(string rule, TimeSpan delta)
        {
            ArgumentNullException.ThrowIfNull(rule);

            var match = UntilPart.Match(rule);
            if (!match.Success || delta == TimeSpan.Zero) return rule;

            var text = match.Groups["v"].Value;
            var upper = text.ToUpperInvariant(); // t and z are accepted in lower case, and written back in upper case
            string shifted;
            try
            {
                if (text.Length == DateOnlyLength)
                {
                    var day = DateTime.ParseExact(text, "yyyyMMdd", CultureInfo.InvariantCulture);
                    var endOfDay = new DateTime(day.Ticks + TimeSpan.TicksPerDay - 1);
                    shifted = (endOfDay + delta).ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                }
                else
                {
                    var utc = upper.EndsWith('Z');
                    var moment = DateTime.ParseExact(upper.TrimEnd('Z'), "yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);
                    shifted = (moment + delta).ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture) + (utc ? "Z" : "");
                }
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
            catch (FormatException)
            {
                return rule; // not a date the rule parser accepts either (ValidateRecurrence refuses it): nothing to move
            }

            return string.Concat(rule.AsSpan(0, match.Groups["v"].Index), shifted, rule.AsSpan(match.Groups["v"].Index + text.Length));
        }

        private const int DateOnlyLength = 8; // yyyyMMdd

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

            if (pattern.Frequency is FrequencyType.Secondly)
                throw new InvalidOperationException($"'{rule}': the shortest repeat is every minute (FREQ=MINUTELY), so SECONDLY is not supported.");

            return pattern;
        }

        [GeneratedRegex(@"^\s*RRULE:", RegexOptions.IgnoreCase | RegexOptions.Compiled, "en-GB")]
        private static partial Regex RulePrefixRegex();


        [GeneratedRegex(@"(?<=^|;)COUNT=(?<n>\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled, "en-GB")]
        private static partial Regex CountPartRegex();

        // UNTIL in one of the two forms a rule holds it in: a date, or a date and time with or without the Z.
        [GeneratedRegex(@"(?<=^|;|:)UNTIL=(?<v>\d{8}(?:T\d{6}Z?)?)(?=;|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled, "en-GB")]
        private static partial Regex UntilPartRegex();
    }
}
