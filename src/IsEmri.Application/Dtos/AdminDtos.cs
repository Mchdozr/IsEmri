namespace IsEmri.Application.Dtos;

public record KycQueueItemDto(
    Guid Id,
    string DisplayName,
    string Phone,
    string District,
    string? TaxNumber,
    int Docs,
    DateTime CreatedAtUtc);

public record KpiDto(
    int WeeklyCompletedOrders,
    double CompletionRate,
    double DisputeRate,
    decimal Gmv,
    decimal TakeRate,
    double AvgMatchSeconds,
    int ActiveCraftsmen,
    int PendingKyc);

public record ResolveDisputeDto(string Resolution, decimal? RefundAmount, string? AdminNote);
// Resolution: ResolvedCustomer | ResolvedCraftsman | Partial

public record UpdateCommissionDto(decimal DefaultCommissionRate, decimal ProCommissionRate, int MaxBidsPerOrder);
