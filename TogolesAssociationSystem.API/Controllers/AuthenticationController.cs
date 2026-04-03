using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[Route("api/authentication")]
public class AuthenticationController(
    IMemberService memberService,
    IMembershipService memberShipService,
    ITokenService tokenService,
    ILogger<AuthenticationController> logger) : ControllerBase
{

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] MemberLoginRequest req)
    {
        if (req == null)
            return Unauthorized();

        Member? member = await memberService.GetMemberByEmail(req.Email);

        if (member == null)
        {
            return Unauthorized(new { message = "Invalid credentials." });
        }

        if (member.LockoutEnd.HasValue && member.LockoutEnd > DateTime.UtcNow)
        {
            return Unauthorized(new { message = "Account locked. Try again later." });
        }

        if (!VerifyPassword(member, req.Password))
        {
            member.FailedLoginAttempts++;

            if (member.FailedLoginAttempts >= 5)
            {
                member.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
                member.FailedLoginAttempts = 0;
            }

            await memberService.UpdateMember(member);
            return Unauthorized(new { message = "Invalid credentials." });
        }

        // Successful login → reset attempts and lockout
        member.FailedLoginAttempts = 0;
        member.LockoutEnd = null;
        await memberService.UpdateMember(member);

        try
        {
            bool hasUnpaid = await memberShipService.HasUnpaidMembershipsAsync(member.Id);
            if (hasUnpaid)
            {
                int removedCount = await memberShipService.RemoveUnpaidMembershipsAsync(member.Id);
                logger.LogInformation("Cleaned up {Count} unpaid membership(s) for member: {MemberId}", removedCount, member.Id);
            }
        }
        catch (Exception ex)
        {
            // Log but don't fail login
            logger.LogError(ex, "Error cleaning up unpaid memberships during login for member: {MemberId}", member.Id);
        }

        // create refresh token
        (string refreshToken, DateTime expireAt) = await tokenService.StoreRefreshToken(member.Email!);

        // set HttpOnly, Secure cookie
        AppendRefreshCookie(refreshToken, expireAt);

        string accessToken = await CreateAccessTokenForMember(member, expiresMinutes: 15);

        if (string.IsNullOrEmpty(accessToken))
        {
            return Unauthorized();
        }

        return Ok(new { accessToken });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        logger.LogInformation("Received token refresh request");
        if (!Request.Cookies.TryGetValue("refreshToken", out string? refreshToken))
        {
            logger.LogWarning("Refresh token cookie not found");
            return Unauthorized(new { message = "Refresh token missing" });
        }

        RefreshToken storedToken = await tokenService.GetRefreshToken(refreshToken);
        logger.LogInformation("Retrieved stored token for refresh token");
        if (storedToken == null || storedToken.ExpiresAt <= DateTime.UtcNow)
        {
            logger.LogWarning("Invalid or expired refresh token");
            return Unauthorized(new { message = "Invalid or expired refresh token" });
        }

        Member? member = await memberService.GetMemberByIdAsync(storedToken.UserId);
        logger.LogInformation("Retrieved member for refresh token");
        if (member == null)
        {
            return Unauthorized(new { message = "User not found" });
        }

        await tokenService.RevokeAsync(storedToken);
        (string newRefreshToken, DateTime newExpireAt) = await tokenService.StoreRefreshToken(member.Email);

        AppendRefreshCookie(newRefreshToken, newExpireAt);

        // Also include member.IsAdmin on refresh-issued access tokens
        string newAccessToken = await CreateAccessTokenForMember(member, expiresMinutes: 15);

        return Ok(new { accessToken = newAccessToken });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] MemberRegisterRequest req)
    {
        logger.LogInformation("Received registration request for email: {Email}", req?.Email);
        if (req == null || string.IsNullOrEmpty(req.Email) || (string.IsNullOrEmpty(req.Password) && string.IsNullOrEmpty(req.PasswordConfirm)))
            return BadRequest("Invalid registration request");

        // Check if user already exists
        bool memberExists = await memberService.CheckMemberExists(req.Email);
        if (memberExists)
            return Conflict("User already exists");

        // Hash the password
        PasswordHasher<Member> passwordHasher = new PasswordHasher<Member>();
        Member member = new Member
        {
            Email = req.Email,
            FirstName = req.FirstName,
            LastName = req.LastName
        };

        member.PasswordHash = passwordHasher.HashPassword(member, req.Password);

        try
        {
            (string? registrationToken, DateTime expires) = await memberService.CreateMember(member);
            logger.LogInformation("Member created successfully for email: {Email}", member.Email);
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
        if (Request.Cookies.TryGetValue("refreshToken", out string? refreshToken))
        {
            RefreshToken storedToken = await tokenService.GetRefreshToken(refreshToken);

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
            Member? existingMember = await memberService.GetMemberByEmail(dto.Email);

            if (existingMember != null)
            {
                // Only update the password hash, do not overwrite other fields
                PasswordHasher<Member> passwordHasher = new PasswordHasher<Member>();
                existingMember.PasswordHash = passwordHasher.HashPassword(existingMember, dto.NewPassword);

                await memberService.UpdateMember(existingMember);

                // Revoke all refresh tokens for this user so existing sessions cannot refresh anymore
                await tokenService.RevokeAllRefreshTokensForUserAsync(existingMember.Id);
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

        PasswordHasher<Member> passwordHasher = new PasswordHasher<Member>();
        PasswordVerificationResult result = passwordHasher.VerifyHashedPassword(member, member.PasswordHash, password);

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
