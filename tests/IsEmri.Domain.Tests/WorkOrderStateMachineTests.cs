using IsEmri.Domain.Enums;
using IsEmri.Domain.WorkOrders;

namespace IsEmri.Domain.Tests;

public class WorkOrderStateMachineTests
{
    [Fact]
    public void Emergency_publish_goes_to_matching()
    {
        Assert.Equal(WorkOrderStatus.Matching, WorkOrderStateMachine.PublishTarget(JobUrgency.Emergency));
    }

    [Fact]
    public void Scheduled_publish_goes_to_collecting_bids()
    {
        Assert.Equal(WorkOrderStatus.CollectingBids, WorkOrderStateMachine.PublishTarget(JobUrgency.Scheduled));
    }

    [Fact]
    public void Assigned_to_enroute_allowed()
    {
        Assert.True(WorkOrderStateMachine.CanTransition(WorkOrderStatus.Assigned, WorkOrderStatus.EnRoute));
    }

    [Fact]
    public void Closed_has_no_transitions()
    {
        Assert.False(WorkOrderStateMachine.CanTransition(WorkOrderStatus.Closed, WorkOrderStatus.Assigned));
    }

    [Fact]
    public void Invalid_transition_throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            WorkOrderStateMachine.EnsureCanTransition(WorkOrderStatus.Draft, WorkOrderStatus.Closed));
    }
}
