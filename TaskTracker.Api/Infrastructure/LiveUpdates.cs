using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TaskTracker.Api.Data;
using TaskTracker.Api.Hardening;

namespace TaskTracker.Api.Infrastructure;

/// <summary>
/// Who is listening, and telling them that something they can see changed. After a change each listening account's
/// view is read again (<see cref="ViewFingerprint"/>), and only the ones that differ are told. The message holds
/// nothing about the change: the app reads again, under the usual rules.
/// <para>
/// Changes made by the account commands run in another process and are not heard of; the apps still read again
/// every minute.
/// </para>
/// </summary>
public sealed class LiveUpdates(
    IServiceScopeFactory scopes, TimeProvider time, IConfiguration configuration, ILogger<LiveUpdates> logger) : BackgroundService
{
    /// <summary>The header naming the open app a request comes from, so it is not told of its own change.</summary>
    public const string ClientHeader = "X-TaskTracker-Client";

    // A burst of writes, such as a drag that changes several rows, is one message.
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(150);

    public sealed class Listener(string? accountId, bool restricted, string? clientId, string? stamp)
    {
        private readonly Channel<bool> signals = Channel.CreateBounded<bool>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

        internal string? AccountId { get; } = accountId;
        internal bool Restricted { get; } = restricted;
        internal string? ClientId { get; } = clientId;
        internal string? Stamp { get; } = stamp;
        internal string Seen { get; set; } = "";

        /// <summary>One item per message to send; completes when the account may no longer listen.</summary>
        public ChannelReader<bool> Signals => signals.Reader;

        internal void Tell() => signals.Writer.TryWrite(true);
        internal void Close() => signals.Writer.TryComplete();
    }

    private sealed record ViewingAs(string? Id, bool Restricted) : ICurrentUser
    {
        public void ActAs(string? ownerId) { }
    }

    private readonly List<Listener> listeners = [];
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Channel<bool> changes = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });
    private HashSet<string> writers = [];
    private readonly Lock writing = new();

    /// <summary>Something may have changed; <paramref name="writer"/> is the open app it came from, if it said.</summary>
    public void Changed(string? writer)
    {
        lock (writing) writers.Add(writer ?? "");
        changes.Writer.TryWrite(true);
    }

    public async Task<Listener> ListenAsync(ICurrentUser user, string? clientId, CancellationToken ct)
    {
        // Held so that no change is compared while this one has not had its first look.
        await gate.WaitAsync(ct);
        try
        {
            using var scope = scopes.CreateScope();
            var accountId = user.Id;
            var stamp = accountId is null ? null : await StampAsync(scope, accountId, ct);
            var listener = new Listener(accountId, user.Restricted, clientId, stamp);
            listener.Seen = await SeenByAsync(scope, listener, ct);
            listeners.Add(listener);
            return listener;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ForgetAsync(Listener listener)
    {
        await gate.WaitAsync(CancellationToken.None);
        listeners.Remove(listener);
        gate.Release();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var _ in changes.Reader.ReadAllAsync(stoppingToken))
        {
            await Task.Delay(Settle, stoppingToken);
            changes.Reader.TryRead(out var _); // covered by the look about to be taken

            HashSet<string> from;
            lock (writing) (from, writers) = (writers, []);
            if (from.Count == 0) continue;

            await gate.WaitAsync(stoppingToken);
            try
            {
                foreach (var account in listeners.GroupBy(l => (l.AccountId, l.Restricted)).ToList())
                    await TellAsync([.. account], from, stoppingToken);
            }
            finally
            {
                gate.Release();
            }
        }
    }

    // The listeners of one account: they see the same.
    private async Task TellAsync(List<Listener> account, HashSet<string> from, CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            if (account[0].AccountId is { } id)
            {
                // A changed password or a disabled account ends what was listening on the old sign-in.
                var stamp = await StampAsync(scope, id, ct);
                foreach (var listener in account.Where(l => l.Stamp != stamp).ToList())
                {
                    listener.Close();
                    listeners.Remove(listener);
                    account.Remove(listener);
                }
                if (account.Count == 0) return;
            }

            var seen = await SeenByAsync(scope, account[0], ct);
            foreach (var listener in account.Where(l => l.Seen != seen))
            {
                listener.Seen = seen;
                // Its own change is already on its screen.
                if (listener.ClientId is null || from.Any(writer => writer != listener.ClientId))
                    listener.Tell();
            }
        }
        catch (Exception error) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(error, "Could not tell the open apps about a change.");
        }
    }

    // Null when the account is gone or disabled; otherwise it changes when its sessions are meant to end.
    private static async Task<string?> StampAsync(IServiceScope scope, string accountId, CancellationToken ct)
    {
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == accountId, ct);
        return user is null || AccountStatus.IsDisabled(user) ? null : user.SecurityStamp;
    }

    private async Task<string> SeenByAsync(IServiceScope scope, Listener listener, CancellationToken ct)
    {
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<TaskDbContext>>();
        await using var db = new TaskDbContext(options, time, new ViewingAs(listener.AccountId, listener.Restricted));
        await db.LoadAccessAsync(ct);
        var admin = listener.AccountId is { } id && id == await Admins.IdAsync(db, configuration, ct);
        return await ViewFingerprint.OfAsync(db, admin, ct);
    }
}
