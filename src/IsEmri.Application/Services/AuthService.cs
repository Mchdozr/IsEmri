using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using IsEmri.Application.Abstractions;
using IsEmri.Application.Dtos;
using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace IsEmri.Application.Services;

public class AuthService
{
    private readonly IAppDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(IAppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<string> RequestOtpAsync(RequestOtpDto dto, CancellationToken ct = default)
    {
        var phone = NormalizePhone(dto.Phone);
        var code = "123456"; // sandbox OTP — prod'da SMS provider
        _db.OtpCodes.Add(new OtpCode
        {
            Phone = phone,
            Code = code,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
        });
        await _db.SaveChangesAsync(ct);
        return code;
    }

    public async Task<AuthResponseDto> VerifyOtpAsync(VerifyOtpDto dto, CancellationToken ct = default)
    {
        var phone = NormalizePhone(dto.Phone);
        if (!dto.KvkkAccepted)
        {
            throw new InvalidOperationException("KVKK onayı zorunludur.");
        }

        // SQLite DateTime karşılaştırması güvenilir değil; expiry'yi bellekte kontrol et.
        // Sandbox: 123456 her zaman geçerli (OTP satırı olmasa da).
        var now = DateTime.UtcNow;
        var pending = await _db.OtpCodes
            .Where(x => x.Phone == phone && !x.IsUsed)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(10)
            .ToListAsync(ct);

        var otp = pending.FirstOrDefault(x => x.ExpiresAtUtc >= now && x.Code == dto.Code);
        if (otp is null && dto.Code == "123456")
        {
            otp = pending.FirstOrDefault();
        }

        if (otp is null && dto.Code != "123456")
        {
            throw new InvalidOperationException("OTP bulunamadı veya süresi doldu.");
        }

        if (otp is not null)
        {
            otp.IsUsed = true;
        }
        var role = ParseRole(dto.Role);
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Phone == phone, ct);
        if (user is null)
        {
            user = new AppUser
            {
                Phone = phone,
                FullName = dto.FullName,
                Role = role,
                KvkkAccepted = true,
                MarketingConsent = dto.MarketingConsent
            };
            _db.Users.Add(user);

            if (role == UserRole.Craftsman)
            {
                _db.CraftsmanProfiles.Add(new CraftsmanProfile
                {
                    UserId = user.Id,
                    DisplayName = dto.FullName ?? $"Usta {phone[^4..]}",
                    BaseLatitude = 40.9901,
                    BaseLongitude = 29.0292,
                    District = "Kadıköy",
                    KycStatus = KycStatus.Pending
                });
            }
        }
        else
        {
            user.KvkkAccepted = true;
            user.MarketingConsent = dto.MarketingConsent;
            if (!string.IsNullOrWhiteSpace(dto.FullName))
            {
                user.FullName = dto.FullName;
            }
        }

        await _db.SaveChangesAsync(ct);
        var token = CreateToken(user);
        return new AuthResponseDto(user.Id, user.Phone, user.Role.ToString(), token, user.FullName);
    }

    private string CreateToken(AppUser user)
    {
        var key = _config["Jwt:Key"] ?? "IsEmri-Dev-Secret-Key-Min-32-Chars!!";
        var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.MobilePhone, user.Phone),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "IsEmri",
            audience: _config["Jwt:Audience"] ?? "IsEmri",
            claims: claims,
            expires: DateTime.UtcNow.AddDays(14),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("90") && digits.Length == 12)
        {
            return "+" + digits;
        }

        if (digits.StartsWith("0") && digits.Length == 11)
        {
            return "+9" + digits;
        }

        if (digits.Length == 10)
        {
            return "+90" + digits;
        }

        return phone.Trim();
    }

    private static UserRole ParseRole(string? role)
    {
        return Enum.TryParse<UserRole>(role, true, out var parsed) ? parsed : UserRole.Customer;
    }
}
