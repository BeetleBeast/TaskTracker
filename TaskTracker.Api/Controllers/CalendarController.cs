using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Hardening;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers
{
    /// <summary>
    /// Tasks in other calendar apps: a feed they subscribe to, behind a secret address, and one task as a file.
    /// </summary>
    [ApiController]
    [Route("api/calendar")]
    public class CalendarController(
        ICalendarRepository calendar, ICurrentUser currentUser, TaskDbContext db, UserManager<AppUser> users, TimeProvider time) : ControllerBase
    {
        private const string ContentType = "text/calendar; charset=utf-8";

        [HttpGet]
        [EndpointSummary("Whether the calendar feed is on")]
        [EndpointDescription("Says whether a feed address exists and since when. The address itself can't be read back.")]
        public async Task<CalendarFeedResponse> GetStatus(CancellationToken ct)
        {
            var feed = await calendar.GetFeedAsync(ct);
            return new CalendarFeedResponse(feed is not null, feed?.CreatedAt);
        }

        [HttpPost("token")]
        [EndpointSummary("Make a new calendar feed address")]
        [EndpointDescription("Switches the feed on and returns its address, to give to a calendar app (Google, Outlook, Apple and others can subscribe to it). The address is shown only in this answer and works like a password: whoever has it can read the dated tasks. An earlier address stops working. With accounts on, each account has a feed of its own tasks; without, there is one feed for the whole list.")]
        public async Task<CalendarTokenResponse> CreateToken(CancellationToken ct)
        {
            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            // To the second, so the time reads back exactly as it was answered.
            var now = time.GetLocalNow().DateTime;
            now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
            await calendar.ReplaceFeedAsync(Hash(token), now, ct);

            var url = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/api/calendar/feed/{token}.ics";
            return new CalendarTokenResponse(token, url, now);
        }

        [HttpDelete("token")]
        [EndpointSummary("Switch the calendar feed off")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> DeleteToken(CancellationToken ct)
        {
            await calendar.DeleteFeedAsync(ct);
            return NoContent();
        }

        // Calendar apps can't send a key or a cookie, so the secret in the address is the credential.
        [AllowAnonymous]
        [HttpGet("feed/{token}.ics")]
        [EndpointSummary("The calendar feed")]
        [EndpointDescription("An iCalendar file of the open tasks that have a due or scheduled date, subtasks included. A due date is the event \"Due: <title>\", a scheduled date the event \"<title>\"; times are wall-clock values without a time zone, 00:00 and 23:59 make an all-day event, any other time lasts 30 minutes, and a repeating task shows its current occurrence. Needs no key or sign-in: the token in the address is the credential. 404 for a token that is wrong, replaced or switched off.")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetFeed(
            string token,
            [FromQuery, Description("Which dates to include: Both (default), Due or Scheduled.")] CalendarDates dates = CalendarDates.Both,
            CancellationToken ct = default)
        {
            var feed = await calendar.FindByTokenAsync(Hash(token), ct);
            // A feed from before accounts were switched on has no owner, so there is no list it may show.
            if (feed is null || (currentUser.Restricted && !await MayServeAsync(feed.OwnerId)))
                return NotFound();
            currentUser.ActAs(feed.OwnerId);
            await db.LoadAccessAsync(ct); // the feed lists the projects shared with its owner too

            // Binding refuses names that aren't in the enum, but accepts any number.
            if (!Enum.IsDefined(dates))
            {
                ModelState.AddModelError(nameof(dates), $"'{dates:D}' is not a choice of dates. Use one of: {string.Join(", ", Enum.GetNames<CalendarDates>())}.");
                return ValidationProblem(ModelState);
            }

            return Calendar(await calendar.ListDatedOpenTasksAsync(ct), dates);
        }

        [HttpGet("/api/tasks/{id:int}/calendar.ics")]
        [EndpointSummary("Download one task as a calendar file")]
        [EndpointDescription("The task's due and scheduled dates as an iCalendar file, whatever its status: a copy, which later changes don't follow. 404 for an unknown task or one with neither date.")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetTask(int id, CancellationToken ct)
        {
            var task = await calendar.FindTaskAsync(id, ct);
            if (task is null) return NotFound();
            if (task.DueDate is null && task.ScheduledDate is null)
                return Problem(statusCode: StatusCodes.Status404NotFound, detail: "This task has no due or scheduled date.");

            return Calendar([task], CalendarDates.Both, $"task-{id}.ics");
        }

        private FileContentResult Calendar(IEnumerable<TaskItem> tasks, CalendarDates dates, string? fileName = null)
        {
            Response.Headers.CacheControl = "private, no-store";
            var body = Encoding.UTF8.GetBytes(CalendarFile.Write(tasks, dates, time.GetUtcNow().UtcDateTime));
            return fileName is null ? File(body, ContentType) : File(body, ContentType, fileName);
        }

        private async Task<bool> MayServeAsync(string? ownerId) =>
            ownerId is not null && await users.FindByIdAsync(ownerId) is { } owner && !AccountStatus.IsDisabled(owner);

        private static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
    }
}
