namespace IsEmri.Domain.Enums;

public enum WorkOrderStatus
{
    Draft = 0,
    Published = 1,
    CollectingBids = 2,
    Matching = 3,
    Assigned = 4,
    EnRoute = 5,
    OnSite = 6,
    PendingExtraApproval = 7,
    AwaitingCustomerConfirm = 8,
    Closed = 9,
    Disputed = 10,
    Cancelled = 11
}
