using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Hardening;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

/// <summary>Sharing needs accounts: with them off these endpoints don't exist.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AccountsOnlyAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (!AccountDefaults.IsEnabled(context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()))
            context.Result = new NotFoundResult();
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}

[ApiController]
[AccountsOnly]
public class SharingController(SharingService sharing) : ControllerBase
{
    [HttpGet("api/account/username")]
    [EndpointSummary("Your username")]
    [EndpointDescription("The name other people find and see you by, or null before you choose one. Needs accounts.")]
    public async Task<ActionResult<UsernameResponse>> GetUsername(CancellationToken ct) => await sharing.UsernameAsync(ct);

    [HttpPut("api/account/username")]
    [EndpointSummary("Choose or change your username")]
    [EndpointDescription("3 to 30 letters, digits, dot, dash or underscore, unique ignoring case (409 when somebody has it). You sign in with your email as before.")]
    public async Task<ActionResult<UsernameResponse>> SetUsername(UsernameRequest request, CancellationToken ct)
    {
        var result = await sharing.SetUsernameAsync(request.Username, ct);
        return result.Problem is { } problem ? this.ToActionResult(problem) : result.Value!;
    }

    [HttpGet("api/account/people")]
    [EndpointSummary("Find people, before there is a group")]
    [EndpointDescription("Usernames containing the search text (at least 2 characters), those starting with it first, at most 8. Leaves out you, disabled and waiting accounts, and never holds an email. For adding people to a group you are about to create. Needs accounts.")]
    public async Task<ActionResult<IReadOnlyList<string>>> FindAnyone([FromQuery] string? search, CancellationToken ct) =>
        Ok(await sharing.PeopleAsync(search, ct));

    [HttpGet("api/groups/{id:int}/members")]
    [EndpointSummary("Who is in a shared group")]
    [EndpointDescription("The owner and the members of the project this group is in, by username. Anyone in the project can ask. 404 for a group you can't see.")]
    public async Task<ActionResult<MembersResponse>> GetMembers(int id, CancellationToken ct)
    {
        var result = await sharing.MembersAsync(id, ct);
        return result.Problem is { } problem ? this.ToActionResult(problem) : result.Value!;
    }

    [HttpGet("api/groups/{id:int}/members/candidates")]
    [EndpointSummary("Find people to add")]
    [EndpointDescription("Usernames containing the search text (at least 2 characters), those starting with it first, at most 8. Leaves out you, the owner, the people already in the project and disabled accounts, and never holds an email. The owner and co-owners can. 404 for a group you can't see.")]
    public async Task<ActionResult<IReadOnlyList<string>>> FindPeople(int id, [FromQuery] string? search, CancellationToken ct)
    {
        var result = await sharing.CandidatesAsync(id, search, ct);
        return result.Problem is { } problem ? this.ToActionResult(problem) : Ok(result.Value);
    }

    [HttpPut("api/groups/{id:int}/members")]
    [EndpointSummary("Add or change a person in a shared group")]
    [EndpointDescription("Adds the person with that username to the group and everything below it, or changes whether they are a co-owner. The owner and co-owners can; only the owner makes or changes a co-owner. You need a username yourself (409). A group inside a shared project, or with one inside it, can't be shared (409). Returns who is in it now.")]
    public async Task<ActionResult<MembersResponse>> SetMember(int id, MemberRequest request, CancellationToken ct)
    {
        var result = await sharing.SetAsync(id, request, ct);
        return result.Problem is { } problem ? this.ToActionResult(problem) : result.Value!;
    }

    [HttpDelete("api/groups/{id:int}/members/{memberId}")]
    [EndpointSummary("Remove a person, or leave")]
    [EndpointDescription("The owner and co-owners remove people (only the owner removes a co-owner); anyone but the owner removes themselves to leave. What you filed the project's tasks in goes with you; your own tasks and groups stay. The owner hands the project over first (409).")]
    public async Task<IActionResult> RemoveMember(int id, string memberId, CancellationToken ct) =>
        this.ToActionResult(await sharing.RemoveAsync(id, memberId, ct));

    [HttpPost("api/groups/{id:int}/owner")]
    [EndpointSummary("Hand a shared project over")]
    [EndpointDescription("Gives the group, with its subgroups, tasks and milestones, to one of its members; you stay on as a co-owner. Only the owner can. What connects it to your other things is cut: groups of yours outside it, blockers, links, parents and milestones outside it. Refused (409) while the new owner has a top-level group of the same name, or a task of it is in another shared project of yours.")]
    public async Task<IActionResult> HandOver(int id, HandoverRequest request, CancellationToken ct) =>
        this.ToActionResult(await sharing.HandOverAsync(id, request.MemberId, ct));
}
