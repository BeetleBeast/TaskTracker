using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>The note rules, checked against an in-memory repository (no HTTP, no SQL).</summary>
public class NoteWorkflowTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 9, 30, 0);

    private readonly FakeNoteRepository repo = new();
    private readonly NoteWorkflow workflow;

    public NoteWorkflowTests()
    {
        repo.TaskIds.Add(1);
        workflow = new NoteWorkflow(repo, new FixedClock(Now));
    }

    [Fact]
    public async Task Add_saves_a_trimmed_note_stamped_with_the_apps_clock()
    {
        var result = await workflow.AddAsync(1, new NoteRequest { Body = "  Chose option B  ", Kind = NoteKind.Decision });

        Assert.True(result.Succeeded);
        var note = result.Value!;
        Assert.NotEqual(0, note.Id);
        Assert.Equal(1, note.TaskId);
        Assert.Equal("Chose option B", note.Body);
        Assert.Equal(NoteKind.Decision, note.Kind);
        Assert.Equal(Now, note.CreatedAt);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task The_kind_is_optional()
    {
        var result = await workflow.AddAsync(1, new NoteRequest { Body = "just a note" });

        Assert.True(result.Succeeded);
        Assert.Null(result.Value!.Kind);
    }

    [Fact]
    public async Task An_unknown_task_is_not_found_and_nothing_is_saved()
    {
        var result = await workflow.AddAsync(99, new NoteRequest { Body = "x" });

        Assert.Equal(ProblemKind.NotFound, result.Problem!.Kind);
        Assert.Equal(0, repo.Saves);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public async Task A_body_that_is_empty_after_trimming_is_a_validation_problem(string body)
    {
        var result = await workflow.AddAsync(1, new NoteRequest { Body = body });

        Assert.Equal(ProblemKind.Validation, result.Problem!.Kind);
        Assert.Contains(nameof(NoteRequest.Body), result.Problem.Errors);
        Assert.Equal(0, repo.Saves);
    }
}
