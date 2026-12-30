using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Cryptography;
using System.Security.Claims;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[Route("api/authentication")]
public class AuthenticationController(
    IMemberService memberService,
    ITokenService tokenService,
    ILogger<AuthenticationController> logger) : ControllerBase
{

    [AllowAnonymous]
    [EnableRateLimiting("AuthLogin")]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] MemberLoginRequest req)
    {
        if (req == null)
            return Unauthorized();

        Member? member = await memberService.GetMemberByEmail(req.Email);

        if (member == null || !member.IsActive)
        {
            return Unauthorized(new { message = "Invalid credentials." });
        }

        if (member.LockoutEnd.HasValue && member.LockoutEnd > DateTime.UtcNow)
        {
            return Unauthorized(new { message = "Invalid credentials." });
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

        if (member.MustChangePassword)
        {
            if (!member.TemporaryPasswordExpiresAt.HasValue || member.TemporaryPasswordExpiresAt.Value <= DateTime.UtcNow)
            {
                return Unauthorized(new { message = "Invalid credentials. Contact an administrator for assistance." });
            }

            member.FailedLoginAttempts = 0;
            member.LockoutEnd = null;
            await memberService.UpdateMember(member);
            return Ok(new { requiresPasswordChange = true });
        }

        // Successful login → reset attempts and lockout
        member.FailedLoginAttempts = 0;
        member.LockoutEnd = null;
        await memberService.UpdateMember(member);

        // create refresh token
        (string refreshToken, DateTime expireAt) = await tokenService.StoreRefreshToken(member.Email!);

        // For cross-domain scenarios (Blazor WASM), return refresh token in response body
        // Client will store it securely in sessionStorage/localStorage
        string accessToken = tokenService.CreateToken(member.Id, member.Email, member.FirstName, member.LastName, member.IsAdmin, expiresMinutes: 15);

        if (string.IsNullOrEmpty(accessToken))
        {
            return Unauthorized();
        }

        return Ok(new
        {
            accessToken,
            refreshToken,
            refreshTokenExpires = expireAt
        });
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthRefresh")]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest? request)
    {
        try
        {
            // Accept refresh token from request body (for Blazor WASM cross-domain scenarios)
            string? refreshToken = request?.RefreshToken;

            // Fallback to cookie for backward compatibility (if using same domain)
            if (string.IsNullOrEmpty(refreshToken) && Request.Cookies.TryGetValue("refreshToken", out string? cookieToken))
            {
                refreshToken = cookieToken;
            }

            if (string.IsNullOrEmpty(refreshToken))
            {
                logger.LogWarning("Refresh token missing from both request body and cookie");
                return Unauthorized(new { message = "Refresh token missing" });
            }

            RefreshToken? storedToken = await tokenService.GetRefreshToken(refreshToken);

            if (storedToken == null || storedToken.ExpiresAt <= DateTime.UtcNow || storedToken.RevokedAt != null)
            {
                logger.LogWarning("Invalid, revoked, or expired refresh token");
                return Unauthorized(new { message = "Invalid or expired refresh token" });
            }

            Member? member = await memberService.GetMemberByIdAsync(storedToken.UserId);

            if (member == null)
            {
                return Unauthorized(new { message = "User not found" });
            }

            if (member.MustChangePassword)
            {
                await tokenService.RevokeAsync(storedToken);
                return Unauthorized(new { message = "Password change required" });
            }

            (string RefreshToken, DateTime expiresAt) = await tokenService.RotateRefreshTokenAsync(storedToken, member.Email);

            // Also include member.IsAdmin on refresh-issued access tokens
            string newAccessToken = tokenService.CreateToken(member.Id, member.Email, member.FirstName, member.LastName, member.IsAdmin, expiresMinutes: 15);

            return Ok(new RefreshTokenResponse
            {
                AccessToken = newAccessToken,
                RefreshToken = RefreshToken,
                RefreshTokenExpires = expiresAt
            });

        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Refresh endpoint failed");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An unexpected error occurred" });
        }
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthRegister")]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] MemberRegisterRequest req)
    {        
        if (req == null ||
            string.IsNullOrWhiteSpace(req.Email) ||
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(req.Email.Trim()) ||
            string.IsNullOrWhiteSpace(req.FirstName) ||
            string.IsNullOrWhiteSpace(req.LastName) ||
            string.IsNullOrWhiteSpace(req.Password) ||
            !IsStrongPassword(req.Password) ||
            !string.Equals(req.Password, req.PasswordConfirm, StringComparison.Ordinal))
        {
            logger.LogWarning("Invalid registration request.");
            return BadRequest(new { message = "Provide a valid email and a strong password that matches its confirmation." });
        }

        bool memberExists = await memberService.CheckMemberExists(req.Email);
        if (memberExists)
        {
            logger.LogWarning("Registration attempt with existing email");
            return Conflict();
        }

        // Hash the password
        PasswordHasher<Member> passwordHasher = new PasswordHasher<Member>();
        Member member = new Member
        {
            Email = req.Email.Trim(),
            FirstName = req.FirstName,
            LastName = req.LastName,
            Telephone = req.Telephone,
            // Record the actual join date server-side; clients must not backdate eligibility.
            MembershipDate = DateTime.UtcNow.Date
        };

        member.PasswordHash = passwordHasher.HashPassword(member, req.Password);

        try
        {
            (string? registrationToken, DateTime expires) = await memberService.CreateMember(member);

            return Ok(new RegistrationResponse
            {
                RegistrationToken = registrationToken,
                ExpiresAt = expires
            });
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while registering the user.");
        }
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthLogout")]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest? request)
    {
        // The WASM client supplies its session-stored token. Keep cookie support for
        // deployments that still use the legacy cookie-based flow.
        string? refreshToken = request?.RefreshToken;
        if (string.IsNullOrWhiteSpace(refreshToken) && Request.Cookies.TryGetValue("refreshToken", out string? cookieToken))
        {
            refreshToken = cookieToken;
        }

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            RefreshToken? storedToken = await tokenService.GetRefreshToken(refreshToken);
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

    [AllowAnonymous]
    [EnableRateLimiting("AuthPasswordReset")]
    [HttpPost("complete-temporary-password")]
    public async Task<IActionResult> CompleteTemporaryPasswordChange([FromBody] CompleteTemporaryPasswordChangeRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.TemporaryPassword) ||
            string.IsNullOrWhiteSpace(request.NewPassword) ||
            !string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal) ||
            !IsStrongPassword(request.NewPassword))
        {
            return BadRequest(new { message = "The temporary password or new password details are invalid. Request a new temporary password from an administrator." });
        }

        try
        {
            Member? member = await memberService.GetMemberByEmail(request.Email.Trim());
            string? rejectionReason = null;
            if (member == null || member.Id == Guid.Empty)
            {
                rejectionReason = "member-not-found";
            }
            else if (!member.IsActive)
            {
                rejectionReason = "member-inactive";
            }
            else if (!member.MustChangePassword)
            {
                rejectionReason = "no-pending-temporary-reset";
            }
            else if (!member.TemporaryPasswordExpiresAt.HasValue || member.TemporaryPasswordExpiresAt.Value <= DateTime.UtcNow)
            {
                rejectionReason = "temporary-password-expired";
            }
            else if (!VerifyPassword(member, request.TemporaryPassword.Trim()))
            {
                rejectionReason = "temporary-password-mismatch";
            }

            if (rejectionReason is not null)
            {
                logger.LogWarning("Temporary password change rejected. Reason: {Reason}; MemberId: {MemberId}.", rejectionReason, member?.Id == Guid.Empty ? null : member?.Id);
                return BadRequest(new { message = "The temporary password is invalid or expired. Request a new one from an administrator." });
            }

            PasswordHasher<Member> passwordHasher = new();
            member.PasswordHash = passwordHasher.HashPassword(member, request.NewPassword);
            member.MustChangePassword = false;
            member.TemporaryPasswordExpiresAt = null;
            member.FailedLoginAttempts = 0;
            member.LockoutEnd = null;
            await memberService.UpdateMember(member);

            (string refreshToken, DateTime expiresAt) = await tokenService.StoreRefreshToken(member.Email!);
            string accessToken = tokenService.CreateToken(member.Id, member.Email, member.FirstName, member.LastName, member.IsAdmin, expiresMinutes: 15);
            return Ok(new { accessToken, refreshToken, refreshTokenExpires = expiresAt });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Temporary password change failed.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Password change could not be completed. Contact an administrator." });
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [EnableRateLimiting("AuthPasswordReset")]
    [HttpPost("admin-reset-password/{memberId:guid}")]
    public async Task<IActionResult> IssueTemporaryPassword(Guid memberId)
    {
        try
        {
            Member? member = await memberService.GetMemberByIdAsync(memberId);
            if (member == null || string.IsNullOrWhiteSpace(member.Email))
            {
                return NotFound(new { message = "Member not found or has no email address." });
            }

            string temporaryPassword = GenerateTemporaryPassword();
            DateTime expiresAt = DateTime.UtcNow.AddHours(24);
            PasswordHasher<Member> passwordHasher = new();
            member.PasswordHash = passwordHasher.HashPassword(member, temporaryPassword);
            member.MustChangePassword = true;
            member.TemporaryPasswordExpiresAt = expiresAt;
            member.FailedLoginAttempts = 0;
            member.LockoutEnd = null;
            await memberService.UpdateMember(member);
            await tokenService.RevokeAllRefreshTokensForUserAsync(member.Id);

            string? administratorId = User.FindFirstValue("member_id") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            logger.LogWarning("Administrator {AdministratorId} issued a temporary password for member {MemberId}; it expires at {ExpiresAt} UTC.", administratorId, member.Id, expiresAt);

            // Return the credential once. Never log or persist it in plaintext.
            return Ok(new { temporaryPassword, expiresAt });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Admin temporary-password issuance failed for member {MemberId}.", memberId);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Temporary password could not be issued." });
        }
    }

    [Authorize]
    [EnableRateLimiting("AuthPasswordReset")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetRequestModel dto)
    {
        // Basic validation
        if (dto == null
            || string.IsNullOrWhiteSpace(dto.Email)
            || string.IsNullOrWhiteSpace(dto.CurrentPassword)
            || string.IsNullOrWhiteSpace(dto.NewPassword)
            || string.IsNullOrWhiteSpace(dto.ConfirmPassword))
        {
            return BadRequest("Invalid request");
        }

        if (dto.NewPassword != dto.ConfirmPassword)
        {
            return BadRequest("Passwords do not match");
        }

        if (!IsStrongPassword(dto.NewPassword))
        {
            return BadRequest("Password must be at least 8 characters and include uppercase, lowercase, a number, and a symbol.");
        }

        string? authenticatedEmail = User.Claims.FirstOrDefault(c =>
            c.Type == "email" || c.Type == ClaimTypes.Email)?.Value;
        if (string.IsNullOrWhiteSpace(authenticatedEmail) ||
            !string.Equals(authenticatedEmail, dto.Email.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        try
        {
            Member? existingMember = await memberService.GetMemberByEmail(dto.Email);

            if (existingMember != null)
            {
                if (!VerifyPassword(existingMember, dto.CurrentPassword))
                {
                    return BadRequest(new { message = "Current password is incorrect." });
                }

                // Only update the password hash, do not overwrite other fields
                PasswordHasher<Member> passwordHasher = new PasswordHasher<Member>();
                existingMember.PasswordHash = passwordHasher.HashPassword(existingMember, dto.NewPassword);
                existingMember.MustChangePassword = false;
                existingMember.TemporaryPasswordExpiresAt = null;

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
        if (member == null || string.IsNullOrWhiteSpace(member.PasswordHash) || string.IsNullOrEmpty(password))
            return false;

        PasswordHasher<Member> passwordHasher = new PasswordHasher<Member>();
        PasswordVerificationResult result = passwordHasher.VerifyHashedPassword(member, member.PasswordHash, password);

        // A valid older hash can require rehashing; it is still a valid password.
        return result != PasswordVerificationResult.Failed;
    }

    private static bool IsStrongPassword(string password)
    {
        return password.Length >= 8 &&
               password.Any(char.IsUpper) &&
               password.Any(char.IsLower) &&
               password.Any(char.IsDigit) &&
               password.Any(ch => !char.IsLetterOrDigit(ch));
    }

    private static string GenerateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%_-+";
        string alphabet = upper + lower + digits + symbols;
        char[] password = new char[20];
        password[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        password[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        password[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        password[3] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];
        for (int i = 4; i < password.Length; i++)
        {
            password[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        }

        for (int i = password.Length - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (password[i], password[j]) = (password[j], password[i]);
        }

        return new string(password);
    }
}
