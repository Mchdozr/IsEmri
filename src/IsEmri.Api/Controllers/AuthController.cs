using IsEmri.Application.Dtos;
using IsEmri.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace IsEmri.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth) => _auth = auth;

    [HttpPost("otp/request")]
    public async Task<ActionResult<object>> RequestOtp(RequestOtpDto dto, CancellationToken ct)
    {
        var code = await _auth.RequestOtpAsync(dto, ct);
        return Ok(new { message = "OTP gönderildi (sandbox)", sandboxCode = code });
    }

    [HttpPost("otp/verify")]
    public async Task<ActionResult<AuthResponseDto>> Verify(VerifyOtpDto dto, CancellationToken ct)
    {
        try
        {
            return Ok(await _auth.VerifyOtpAsync(dto, ct));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
