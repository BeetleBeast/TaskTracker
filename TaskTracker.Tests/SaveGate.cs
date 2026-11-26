using Microsoft.EntityFrameworkCore.Diagnostics;

namespace TaskTracker.Tests;

/// <summary>
/// Makes races between requests happen on purpose. Once armed for N saves, it holds each request
/// that reaches SaveChanges until N of them are waiting, then lets them all go at once. By then
/// every one of them has done its reads and checks, so they really do race to write, every time.
/// After those N saves it is disarmed again and stays out of the way.
/// </summary>
public sealed class SaveGate : SaveChangesInterceptor
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(15);

    private readonly object _lock = new();
    private TaskCompletionSource? _open;
    private int _stillToArrive;

    /// <summary>Hold the next <paramref name="saves"/> saves until all of them have arrived.</summary>
    public void Arm(int saves)
    {
        lock (_lock)
        {
            _open = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _stillToArrive = saves;
        }
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        TaskCompletionSource? gate;
        lock (_lock)
        {
            gate = _open;
            if (gate is not null && --_stillToArrive == 0)
            {
                _open = null;
                gate.SetResult();
            }
        }

        if (gate is not null)
        {
            try
            {
                await gate.Task.WaitAsync(MaxWait, cancellationToken);
            }
            catch (TimeoutException)
            {
                // Fewer saves came than the test expected. Disarm so later tests aren't held, and
                // fail this request loudly (a 500) so the test shows it.
                lock (_lock)
                {
                    if (_open == gate) _open = null;
                }
                throw;
            }
        }

        return result;
    }
}
