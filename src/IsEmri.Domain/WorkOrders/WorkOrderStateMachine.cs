using IsEmri.Domain.Enums;

namespace IsEmri.Domain.WorkOrders;

public static class WorkOrderStateMachine
{
    private static readonly Dictionary<WorkOrderStatus, HashSet<WorkOrderStatus>> Allowed = new()
    {
        [WorkOrderStatus.Draft] = [WorkOrderStatus.Published, WorkOrderStatus.Cancelled],
        [WorkOrderStatus.Published] =
        [
            WorkOrderStatus.CollectingBids,
            WorkOrderStatus.Matching,
            WorkOrderStatus.Cancelled
        ],
        [WorkOrderStatus.CollectingBids] =
        [
            WorkOrderStatus.Assigned,
            WorkOrderStatus.Cancelled
        ],
        [WorkOrderStatus.Matching] =
        [
            WorkOrderStatus.Assigned,
            WorkOrderStatus.Cancelled
        ],
        [WorkOrderStatus.Assigned] =
        [
            WorkOrderStatus.EnRoute,
            WorkOrderStatus.Cancelled
        ],
        [WorkOrderStatus.EnRoute] =
        [
            WorkOrderStatus.OnSite,
            WorkOrderStatus.Cancelled
        ],
        [WorkOrderStatus.OnSite] =
        [
            WorkOrderStatus.PendingExtraApproval,
            WorkOrderStatus.AwaitingCustomerConfirm,
            WorkOrderStatus.Cancelled
        ],
        [WorkOrderStatus.PendingExtraApproval] =
        [
            WorkOrderStatus.OnSite,
            WorkOrderStatus.Cancelled
        ],
        [WorkOrderStatus.AwaitingCustomerConfirm] =
        [
            WorkOrderStatus.Closed,
            WorkOrderStatus.Disputed
        ],
        [WorkOrderStatus.Disputed] = [WorkOrderStatus.Closed],
        [WorkOrderStatus.Closed] = [],
        [WorkOrderStatus.Cancelled] = []
    };

    public static bool CanTransition(WorkOrderStatus from, WorkOrderStatus to)
    {
        return Allowed.TryGetValue(from, out var next) && next.Contains(to);
    }

    public static void EnsureCanTransition(WorkOrderStatus from, WorkOrderStatus to)
    {
        if (!CanTransition(from, to))
        {
            throw new InvalidOperationException($"Geçersiz durum geçişi: {from} → {to}");
        }
    }

    public static WorkOrderStatus PublishTarget(JobUrgency urgency)
    {
        return urgency == JobUrgency.Emergency
            ? WorkOrderStatus.Matching
            : WorkOrderStatus.CollectingBids;
    }
}
