using TaskTracker.Api.Service;

namespace TaskTracker.Tests;

/// <summary>The order a batch is worked through: whatever must go first does, otherwise as sent.</summary>
public class BatchOrderTests
{
    [Fact]
    public void With_nothing_to_wait_for_the_order_is_the_order_sent()
    {
        var (order, stuck) = BatchOrder.Sort([5, 3, 9], []);

        Assert.Equal([5, 3, 9], order);
        Assert.Empty(stuck);
    }

    [Fact]
    public void A_task_goes_after_the_ones_that_must_go_before_it_and_the_rest_keep_their_place()
    {
        // 1 must wait for 3 and 2; 4 is free.
        var (order, stuck) = BatchOrder.Sort([1, 4, 2, 3], [(3, 1), (2, 1)]);

        Assert.Equal([4, 2, 3, 1], order);
        Assert.Empty(stuck);
    }

    [Fact]
    public void A_chain_is_worked_through_from_its_start_whatever_the_order_sent()
    {
        var (order, _) = BatchOrder.Sort([30, 20, 10], [(10, 20), (20, 30)]);

        Assert.Equal([10, 20, 30], order);
    }

    [Fact]
    public void A_pair_naming_a_task_outside_the_batch_is_ignored_and_so_is_a_repeat_or_a_self_pair()
    {
        var (order, stuck) = BatchOrder.Sort([2, 1], [(99, 1), (2, 98), (1, 1), (2, 1), (2, 1)]);

        Assert.Equal([2, 1], order);
        Assert.Empty(stuck);
    }

    [Fact]
    public void Tasks_in_a_loop_and_the_ones_waiting_for_them_cannot_be_placed()
    {
        // 1 and 2 wait for each other, 3 waits for 2, 4 is free, 5 waits for 4.
        var (order, stuck) = BatchOrder.Sort([3, 1, 4, 2, 5], [(1, 2), (2, 1), (2, 3), (4, 5)]);

        Assert.Equal([4, 5], order);
        Assert.Equal([3, 1, 2], stuck);
    }
}
