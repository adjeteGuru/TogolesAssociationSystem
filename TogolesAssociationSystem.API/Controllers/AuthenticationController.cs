using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

/// Pseudocode / Plan (detailed):
/// - Validate incoming request (null checks)
/// - Fetch member by email. If member not found -> return Unauthorized (do NOT attempt to access member properties)
/// - Check for lockout after ensuring member exists
/// - Verify password:
///     - If incorrect: increment FailedLoginAttempts, apply lockout if threshold reached, persist update, return Unauthorized
///     - If correct: reset FailedLoginAttempts and LockoutEnd, persist update
/// - Generate and store refresh token; set HttpOnly Secure SameSite=None cookie
/// - Create short-lived access token including isAdmin claim and return it
/// - Refresh endpoint:
///     - Read refresh token from cookie; validate stored token and expiry
///     - Fetch member by id; revoke old token; create and store new refresh token + cookie; create new access token and return it
/// - Register:
///     - Validate payload
///     - Check if member exists
///     - Hash password, create member via service; return registration token and expiry or internal error
/// - Logout:
///     - Try to read refresh token cookie; if present revoke stored token
///     - Delete cookie and return success
/// - Reset password:
///     - Validate payload and matching passwords
///     - If member exists: hash new password, update member, revoke all refresh tokens for user
///     - Return generic success message (do not reveal existence)
///
/// - Helper methods:
///     - AppendRefreshCookie(token, expires)
///     - CreateAccessTokenForMember(member, minutes)
///
/// - Ensure no null dereferences and reduce duplicated cookie-append code.
/// - Improve error handling: avoid rethrowing generic exceptions to caller.

[ApiController]
[Route("api/authentication")]
public class AuthenticationController : ControllerBase
{
    private readonly IMemberService memberService;
    private readonly ITokenService tokenService;
    private readonly IMapper mapper;

    public AuthenticationController(
        IMemberService memberService,
        ITokenService tokenService,
        IMapper mapper)
    {
        this.memberService = memberService;
        this.tokenService = tokenService;
        this.mapper = mapper;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] MemberLoginRequest req)
    {
        if (req == null)
            return Unauthorized();

        var member = await memberService.GetMemberByEmail(req.Email);

        // If member not found, do not attempt to access properties
        if (member == null)
        {
            // Intentionally generic message to prevent user enumeration
            return Unauthorized(new { message = "Invalid credentials." });
        }

        // Check lockout after confirming member exists
        if (member.LockoutEnd.HasValue && member.LockoutEnd > DateTime.UtcNow)
        {
            return Unauthorized(new { message = "Account locked. Try again later." });
        }

        // Verify password
        if (!VerifyPassword(member, req.Password))
        {
            member.FailedLoginAttempts++;

            if (member.FailedLoginAttempts >= 5)
            {
                member.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
                member.FailedLoginAttempts = 0; // reset after lockout
            }

            await memberService.UpdateMember(member);

            return Unauthorized(new { message = "Invalid credentials." });
        }

        // Successful login → reset attempts and lockout
        member.FailedLoginAttempts = 0;
        member.LockoutEnd = null;
        await memberService.UpdateMember(member);

        // create refresh token
        (string refreshToken, DateTime expireAt) = await tokenService.StoreRefreshToken(member.Email);

        // set HttpOnly, Secure cookie
        AppendRefreshCookie(refreshToken, expireAt);

        // Pass member.IsAdmin so the token always contains the isAdmin claim
        var accessToken = await CreateAccessTokenForMember(member, expiresMinutes: 15);

        if (string.IsNullOrEmpty(accessToken))
        {
            // Defensive: if token service failed
            return Unauthorized();
        }

        return Ok(new { accessToken });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        if (!Request.Cookies.TryGetValue("refreshToken", out var refreshToken))
        {
            return Unauthorized(new { message = "Refresh token missing" });
        }

        var storedToken = await tokenService.GetRefreshToken(refreshToken);

        if (storedToken == null || storedToken.ExpiresAt <= DateTime.UtcNow)
        {
            return Unauthorized(new { message = "Invalid or expired refresh token" });
        }

        var member = await memberService.GetMemberByIdAsync(storedToken.UserId);
        if (member == null)
        {
            return Unauthorized(new { message = "User not found" });
        }

        await tokenService.RevokeAsync(storedToken);

        (string newRefreshToken, DateTime newExpireAt) = await tokenService.StoreRefreshToken(member.Email);

        AppendRefreshCookie(newRefreshToken, newExpireAt);

        // Also include member.IsAdmin on refresh-issued access tokens
        var newAccessToken = await CreateAccessTokenForMember(member, expiresMinutes: 15);

        return Ok(new { accessToken = newAccessToken });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] MemberRegisterRequest req)
    {
        if (req == null || string.IsNullOrEmpty(req.Email) || string.IsNullOrEmpty(req.Password))
            return BadRequest("Invalid registration request");

        // Check if user already exists
        var memberExists = await memberService.CheckMemberExists(req.Email);
        if (memberExists)
            return Conflict("User already exists");

        // Hash the password
        var passwordHasher = new PasswordHasher<Member>();
        var member = new Member
        {
            Email = req.Email,
            FirstName = req.FirstName,
            LastName = req.LastName,
            Telephone = req.Telephone,
            Address = req.Address,
            City = req.City,
            Postcode = req.Postcode
        };

        member.PasswordHash = passwordHasher.HashPassword(member, req.Password);

        try
        {
            var (registrationToken, expires) = await memberService.CreateMember(member);

            return Ok(new RegistrationResponse
            {
                RegistrationToken = registrationToken,
                ExpiresAt = expires
            });
        }
        catch (Exception)
        {
            // Do not expose internal details
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while registering the user.");
        }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        // Read refresh token from cookie
        if (Request.Cookies.TryGetValue("refreshToken", out var refreshToken))
        {
            var storedToken = await tokenService.GetRefreshToken(refreshToken);

            if (storedToken != null && storedToken.RevokedAt == null)
            {
                await tokenService.RevokeAsync(storedToken);
            }
        }

        // Remove cookie
        Response.Cookies.Delete("refreshToken", new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/"
        });

        return Ok(new { message = "Logged out successfully" });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetRequestModel dto)
    {
        // Basic validation
        if (dto == null
            || string.IsNullOrWhiteSpace(dto.Email)
            || string.IsNullOrWhiteSpace(dto.NewPassword)
            || string.IsNullOrWhiteSpace(dto.ConfirmPassword))
        {
            return BadRequest("Invalid request");
        }

        if (dto.NewPassword != dto.ConfirmPassword)
        {
            return BadRequest("Passwords do not match");
        }

        try
        {
            var member = await memberService.GetMemberByEmail(dto.Email);

            if (member != null)
            {
                var passwordHasher = new PasswordHasher<Member>();
                member.PasswordHash = passwordHasher.HashPassword(member, dto.NewPassword);

                await memberService.UpdateMember(member);

                // Revoke all refresh tokens for this user so existing sessions cannot refresh anymore
                await tokenService.RevokeAllRefreshTokensForUserAsync(member.Id);
            }

            return Ok(new { message = "If an account exists for that email, the password has been reset." });
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while resetting the password.");
        }
    }

    private static bool VerifyPassword(Member member, string password)
    {
        if (member == null)
            return false;

        var passwordHasher = new PasswordHasher<Member>();
        var result = passwordHasher.VerifyHashedPassword(member, member.PasswordHash, password);

        return result == PasswordVerificationResult.Success;
    }

    private void AppendRefreshCookie(string refreshToken, DateTime expires)
    {
        Response.Cookies.Append("refreshToken", refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = expires,
            Path = "/"
        });
    }

    private Task<string> CreateAccessTokenForMember(Member member, int expiresMinutes = 15)
    {
        return tokenService.CreateToken(member.Id, member.Email, member.FirstName, member.LastName, member.IsAdmin, expiresMinutes);
    }
}
