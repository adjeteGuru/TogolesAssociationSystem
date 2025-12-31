using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[Route("api/authentication")]
public class AuthenticationController : ControllerBase
{
    private readonly IMemberService memberService;
    private readonly ITokenService tokenService;
    private readonly IMapper mapper;
    private readonly ILogger<AuthenticationController> logger;

    public AuthenticationController(
        IMemberService memberService,
        ITokenService tokenService,
        IMapper mapper,
        ILogger<AuthenticationController> logger)
    {
        this.memberService = memberService;
        this.tokenService = tokenService;
        this.mapper = mapper;
        this.logger = logger;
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
        logger.LogInformation("Received token refresh request");
        if (!Request.Cookies.TryGetValue("refreshToken", out var refreshToken))
        {
            logger.LogWarning("Refresh token cookie not found");
            return Unauthorized(new { message = "Refresh token missing" });
        }

        var storedToken = await tokenService.GetRefreshToken(refreshToken);
        logger.LogInformation("Retrieved stored token for refresh token");
        if (storedToken == null || storedToken.ExpiresAt <= DateTime.UtcNow)
        {
            logger.LogWarning("Invalid or expired refresh token");
            return Unauthorized(new { message = "Invalid or expired refresh token" });
        }

        var member = await memberService.GetMemberByIdAsync(storedToken.UserId);
        logger.LogInformation("Retrieved member for refresh token");
        if (member == null)
        {
            return Unauthorized(new { message = "User not found" });
        }

        logger.LogInformation("Revoking old refresh token");
        await tokenService.RevokeAsync(storedToken);
        logger.LogInformation("Storing new refresh token");
        (string newRefreshToken, DateTime newExpireAt) = await tokenService.StoreRefreshToken(member.Email);
        logger.LogInformation("Appending new refresh token cookie");
        AppendRefreshCookie(newRefreshToken, newExpireAt);
        logger.LogInformation("Creating new access token for member");
        // Also include member.IsAdmin on refresh-issued access tokens
        var newAccessToken = await CreateAccessTokenForMember(member, expiresMinutes: 15);

        return Ok(new { accessToken = newAccessToken });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] MemberRegisterRequest req)
    {
        logger.LogInformation("Received registration request for email: {Email}", req?.Email);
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
