using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>A tag that is in use and how many tasks have it.</summary>
    public record TagResponse(
        [property: Description("The tag in lower case. Tags are matched ignoring case, so tasks that spell it Home and home are counted together. Pass it as tag=... to list those tasks.")] string Tag,
        [property: Description("How many tasks have this tag (each task counted once), among the tasks that match the status and group filters.")] int Count);
}
