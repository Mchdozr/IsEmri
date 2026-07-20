using IsEmri.Domain.Enums;

namespace IsEmri.Application.Dtos;

public record CreateWorkOrderDto(
    Guid CategoryId,
    Guid AddressId,
    JobUrgency Urgency,
    string Title,
    string Description,
    DateTime? PreferredStartUtc,
    DateTime? PreferredEndUtc,
    IReadOnlyList<string>? MediaUrls);

public record WorkOrderDto(
    Guid Id,
    string PublicCode,
    WorkOrderStatus Status,
    JobUrgency Urgency,
    string Title,
    string Description,
    string CategoryName,
    decimal QuotedAmount,
    decimal ExtraAmount,
    decimal TotalAmount,
    Guid? CraftsmanProfileId,
    string? CraftsmanName,
    DateTime CreatedAtUtc,
    IReadOnlyList<string> MediaUrls,
    IReadOnlyList<StatusHistoryDto> Timeline);

public record StatusHistoryDto(WorkOrderStatus From, WorkOrderStatus To, string? Note, DateTime AtUtc);

public record BidDto(Guid Id, Guid CraftsmanProfileId, string CraftsmanName, decimal Amount, string? Message, double Rating, bool IsPro, DateTime CreatedAtUtc);

public record PlaceBidDto(decimal Amount, string? Message);

public record ExtraChargeDto(decimal Amount, string Description);

public record UpdateLocationDto(double Latitude, double Longitude);
