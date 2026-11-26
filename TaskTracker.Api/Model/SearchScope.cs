using System.ComponentModel;

namespace TaskTracker.Api.Model
{
    [Description("Where the search text is looked for. TitleAndDescription: in the title or the description (the default). Title: in the title only.")]
    public enum SearchScope
    {
        TitleAndDescription = 0,
        Title = 1
    }
}
