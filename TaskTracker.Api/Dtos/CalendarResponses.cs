using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    public record CalendarFeedResponse(
        [property: Description("True when a feed address exists.")] bool Enabled,
        [property: Description("When the current address was made (a wall-clock time), or null when the feed is off.")] DateTime? CreatedAt);

    public record CalendarTokenResponse(
        [property: Description("The new secret. It is shown only here: the API stores its hash.")] string Token,
        [property: Description("The address to give a calendar app, built from the address this request came in on.")] string Url,
        [property: Description("When it was made (a wall-clock time).")] DateTime CreatedAt);
}
