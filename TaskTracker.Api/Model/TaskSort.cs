using System.ComponentModel;

namespace TaskTracker.Api.Model
{
    [Description("What the task list is sorted by. DueDate (the default), ScheduledDate and Priority: tasks that don't have the field always come last, in either direction. CreatedAt, UpdatedAt and Title: every task has them. Rank: the manual order among siblings (use it with parentId or topLevel=true; without either it sorts by rank across all the lists). Ties are broken by id.")]
    public enum TaskSort
    {
        DueDate = 0,
        ScheduledDate = 1,
        Priority = 2,
        CreatedAt = 3,
        UpdatedAt = 4,
        Title = 5,
        Rank = 6
    }

    [Description("Sort direction. Asc: smallest, earliest or A first (the default). Desc: largest, latest or Z first.")]
    public enum SortOrder
    {
        Asc = 0,
        Desc = 1
    }
}
