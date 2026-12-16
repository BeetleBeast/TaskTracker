using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

/// <summary>
/// Usernames, and who is in a shared project. A project is a group somebody else is a member of, with everything below
/// it; one subtree has one set of members, so no shared group sits inside another.
/// </summary>
public class SharingService(TaskDbContext db, ICurrentUser currentUser, Handover handover)
{
    private string Me => currentUser.Id!;

    public async Task<UsernameResponse> UsernameAsync(CancellationToken ct) =>
        new(await db.Users.Where(u => u.Id == Me).Select(u => u.Handle).SingleAsync(ct));

    public async Task<ServiceResult<UsernameResponse>> SetUsernameAsync(string username, CancellationToken ct)
    {
        var user = await db.Users.SingleAsync(u => u.Id == Me, ct);
        user.Handle = username;

        if (await db.Users.AnyAsync(u => u.Handle == username && u.Id != user.Id, ct))
            return Taken(username);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (!ct.IsCancellationRequested)
        {
            // Somebody took it since the check: the unique index refused it.
            return Taken(username);
        }
        return new UsernameResponse(username);
    }

    public async Task<ServiceResult<MembersResponse>> MembersAsync(int groupId, CancellationToken ct)
    {
        if (await OwnerOfSeenAsync(groupId, ct) is not { } ownerId) return ServiceProblem.NotFound();
        // A subgroup has its project's members.
        var project = db.Access?.ProjectOf.GetValueOrDefault(groupId, groupId) ?? groupId;
        return await ListAsync(project, ownerId, ct);
    }

    /// <summary>Who the owner or a co-owner could add, by a part of their username.</summary>
    public async Task<ServiceResult<IReadOnlyList<string>>> CandidatesAsync(int groupId, string? search, CancellationToken ct)
    {
        if (await OwnerOfSeenAsync(groupId, ct) is not { } ownerId) return ServiceProblem.NotFound();
        if (RoleIn(groupId, ownerId) < ProjectRole.CoOwner)
            return ServiceProblem.Forbidden("Only the project's owner or a co-owner may add people.");
        if (SearchText(search) is not { } text) return Array.Empty<string>();

        var project = db.Access?.ProjectOf.GetValueOrDefault(groupId, groupId) ?? groupId;
        var outside = db.Users.Where(u => u.Id != ownerId
            && !db.GroupMembers.IgnoreQueryFilters().Any(m => m.GroupId == project && m.UserId == u.Id));
        return await FindAsync(outside, text, ct);
    }

    /// <summary>Who could be added to a group that does not exist yet.</summary>
    public async Task<IReadOnlyList<string>> PeopleAsync(string? search, CancellationToken ct) =>
        SearchText(search) is { } text ? await FindAsync(db.Users, text, ct) : [];

    // One letter would list half of everybody.
    private static string? SearchText(string? search) => search?.Trim() is { Length: >= 2 } text ? text : null;

    // The usernames among these that hold the text, those starting with it first.
    private async Task<List<string>> FindAsync(IQueryable<AppUser> users, string text, CancellationToken ct) =>
        await users
            .Where(u => u.Handle != null && u.Handle.Contains(text) && u.Id != Me
                && u.RequestedAt == null // waiting for approval
                && u.LockoutEnd != DateTimeOffset.MaxValue) // disabled
            .OrderByDescending(u => u.Handle!.StartsWith(text))
            .ThenBy(u => u.Handle)
            .Take(8)
            .Select(u => u.Handle!)
            .ToListAsync(ct);

    public async Task<ServiceResult<MembersResponse>> SetAsync(int groupId, MemberRequest request, CancellationToken ct)
    {
        if (await OwnerOfSeenAsync(groupId, ct) is not { } ownerId) return ServiceProblem.NotFound();
        var role = RoleIn(groupId, ownerId);
        if (role < ProjectRole.CoOwner)
            return ServiceProblem.Forbidden("Only the project's owner or a co-owner may add people.");

        if (await NestedAsync(groupId, ownerId, ct) is { } nested) return nested;

        if (await db.Users.Where(u => u.Id == Me).Select(u => u.Handle).SingleAsync(ct) is null)
            return ServiceProblem.Conflict("Choose a username first", "Choose a username first. The people you share with see it instead of your email.");

        var name = request.Username.Trim();
        var person = await db.Users.Where(u => u.Handle == name && u.RequestedAt == null).Select(u => new { u.Id, u.Handle }).SingleOrDefaultAsync(ct);
        if (person is null) return Invalid($"Nobody has the username {name}.");
        if (person.Id == Me) return Invalid("That is you.");
        if (person.Id == ownerId) return Invalid($"{person.Handle} owns this project.");

        var member = await db.GroupMembers.IgnoreQueryFilters().SingleOrDefaultAsync(m => m.GroupId == groupId && m.UserId == person.Id, ct);
        if (role != ProjectRole.Owner && (request.CoOwner || member?.CoOwner == true))
            return ServiceProblem.Forbidden("Only the project's owner may make or change a co-owner.");

        if (member is null)
            db.GroupMembers.Add(new GroupMember { GroupId = groupId, UserId = person.Id, CoOwner = request.CoOwner });
        else
            member.CoOwner = request.CoOwner;
        await db.SaveChangesAsync(ct);

        return await ListAsync(groupId, ownerId, ct);
    }

    /// <summary>Takes a person out of the project; yourself is leaving.</summary>
    public async Task<ServiceResult> RemoveAsync(int groupId, string memberId, CancellationToken ct)
    {
        if (await OwnerOfSeenAsync(groupId, ct) is not { } ownerId) return ServiceProblem.NotFound();

        if (memberId == ownerId)
            return memberId == Me
                ? ServiceProblem.Conflict("You own this project", "Hand the project over first.")
                : ServiceProblem.NotFound();

        var role = RoleIn(groupId, ownerId);
        if (memberId != Me && role < ProjectRole.CoOwner)
            return ServiceProblem.Forbidden("Only the project's owner or a co-owner may remove people.");

        var member = await db.GroupMembers.IgnoreQueryFilters().SingleOrDefaultAsync(m => m.GroupId == groupId && m.UserId == memberId, ct);
        if (member is null) return ServiceProblem.NotFound();
        if (memberId != Me && member.CoOwner && role != ProjectRole.Owner)
            return ServiceProblem.Forbidden("Only the project's owner may remove a co-owner.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.GroupMembers.Remove(member);
        await db.SaveChangesAsync(ct);
        await DropFilingsAsync(memberId, ct);
        await transaction.CommitAsync(ct);
        await db.LoadAccessAsync(ct);
        return ServiceResult.Success();
    }

    /// <summary>The owner gives the project to a member.</summary>
    public async Task<ServiceResult> HandOverAsync(int groupId, string memberId, CancellationToken ct)
    {
        if (await OwnerOfSeenAsync(groupId, ct) is not { } ownerId) return ServiceProblem.NotFound();
        if (ownerId != Me) return ServiceProblem.Forbidden("Only the project's owner may hand it over.");

        var result = await handover.RunAsync(groupId, memberId, ct);
        if (result.Succeeded)
            await db.LoadAccessAsync(ct);
        return result;
    }

    // The filings of an account on tasks it can no longer see.
    private async Task DropFilingsAsync(string userId, CancellationToken ct)
    {
        var scope = await AccessScope.LoadAsync(db, userId, ct);
        var seen = scope.TaskIds;
        await db.Filings.IgnoreQueryFilters()
            .Where(f => db.Groups.IgnoreQueryFilters().Any(g => g.Id == f.GroupId && g.OwnerId == userId)
                && db.Tasks.IgnoreQueryFilters().Any(t => t.Id == f.TaskId && t.OwnerId != userId && !seen.Contains(t.Id)))
            .ExecuteDeleteAsync(ct);
    }

    // Who owns the group, or null when the caller may not see it.
    private Task<string?> OwnerOfSeenAsync(int groupId, CancellationToken ct) =>
        db.Groups.Where(g => g.Id == groupId).Select(g => g.OwnerId).SingleOrDefaultAsync(ct);

    private ProjectRole RoleIn(int groupId, string ownerId) => ownerId == Me ? ProjectRole.Owner : db.Access!.Groups[groupId];

    // Only the shared group itself, or a group with nothing shared above or below it, can be given members.
    private async Task<ServiceProblem?> NestedAsync(int groupId, string ownerId, CancellationToken ct)
    {
        var groups = await db.Groups.IgnoreQueryFilters().AsNoTracking()
            .Where(g => g.OwnerId == ownerId).Select(g => new GroupLink(g.Id, g.ParentId)).ToListAsync(ct);
        var ids = groups.Select(g => g.Id).ToList();
        var shared = (await db.GroupMembers.IgnoreQueryFilters().Where(m => ids.Contains(m.GroupId)).Select(m => m.GroupId).ToListAsync(ct)).ToHashSet();

        var parents = groups.ToDictionary(g => g.Id, g => g.ParentId);
        for (var above = parents.GetValueOrDefault(groupId); above is { } id; above = parents.GetValueOrDefault(id))
            if (shared.Contains(id))
                return ServiceProblem.Conflict("Already shared", "This group is inside a shared project. Its people are added there.");

        return new GroupTree(groups).SubtreeOf(groupId).Any(id => id != groupId && shared.Contains(id))
            ? ServiceProblem.Conflict("A group inside is shared", "A group inside this one is shared already, and a shared project can't hold another.")
            : null;
    }

    private async Task<MembersResponse> ListAsync(int groupId, string ownerId, CancellationToken ct)
    {
        var owner = await db.Users.Where(u => u.Id == ownerId).Select(u => new PersonResponse(u.Id, u.Handle)).SingleAsync(ct);
        var members = await (
                from member in db.GroupMembers.IgnoreQueryFilters()
                join user in db.Users on member.UserId equals user.Id
                where member.GroupId == groupId
                orderby user.Handle
                select new MemberResponse(user.Id, user.Handle, member.CoOwner))
            .ToListAsync(ct);
        return new MembersResponse(owner, members);
    }

    private static ServiceProblem Taken(string username) =>
        ServiceProblem.Conflict("Username taken", $"Somebody already has the username {username}.");

    private static ServiceProblem Invalid(string message) => ServiceProblem.Validation(nameof(MemberRequest.Username), message);
}
