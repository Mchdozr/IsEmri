namespace IsEmri.Application.Dtos;

public record RequestOtpDto(string Phone);
public record VerifyOtpDto(string Phone, string Code, bool KvkkAccepted, bool MarketingConsent, string? FullName, string Role = "Customer");
public record AuthResponseDto(Guid UserId, string Phone, string Role, string Token, string? FullName);
