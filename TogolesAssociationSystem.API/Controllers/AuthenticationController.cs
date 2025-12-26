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

        // Get member by email/username
        var member = await memberService.GetMemberByEmail(req.Email);

        // Check lockout before login
        if (member.LockoutEnd.HasValue && member.LockoutEnd > DateTime.UtcNow)
        {
            return Unauthorized(new { message = "Account locked. Try again later." });
        }

        if (member == null || !VerifyPassword(member, req.Password))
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

        // Successful login → reset attempts
        member.FailedLoginAttempts = 0;
        member.LockoutEnd = null;

        await memberService.UpdateMember(member);

        // create refresh token
        (string refreshToken, DateTime expireAt) = await tokenService.StoreRefreshToken(member.Email);

        // set HttpOnly, Secure cookie
        Response.Cookies.Append("refreshToken", refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            // Allow cross-site use from the Blazor client (different port/origin)
            SameSite = SameSiteMode.None,
            Expires = expireAt,
            Path = "/"
        });
        var accessToken = await tokenService.CreateToken(member.Id, member.Email, member.FirstName, member.LastName, expiresMinutes: 15);
        // Remove _configuration usage, always issue access token for now
        if (string.IsNullOrEmpty(accessToken))
        {
            // Defensive: if token service failed to return a valid member/email
            return Unauthorized();
        }

        return Ok(new { accessToken });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        // 1. Read refresh token from HttpOnly cookie
        if (!Request.Cookies.TryGetValue("refreshToken", out var refreshToken))
        {
            return Unauthorized(new { message = "Refresh token missing" });
        }

        // 2. Hash the token (since you store hashed values in DB)
        // 3. Look up the refresh token in DB
        var storedToken = await tokenService.GetRefreshToken(refreshToken);

        if (storedToken == null || storedToken.ExpiresAt < DateTime.UtcNow)
        {
            return Unauthorized(new { message = "Invalid or expired refresh token" });
        }

        // 4. Get the user
        var member = await memberService.GetMemberByIdAsync(storedToken.UserId);
        if (member == null)
        {
            return Unauthorized(new { message = "User not found" });
        }

        // Revoke the old refresh token
        await tokenService.RevokeAsync(storedToken);

        // Issue a new refresh token
        (string newRefreshToken, DateTime newExpireAt) = await tokenService.StoreRefreshToken(member.Email);

        Response.Cookies.Append("refreshToken", newRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = newExpireAt,
            Path = "/"
        });

        // Issue a new access token
        var newAccessToken = await tokenService.CreateToken(member.Id, member.Email, member.FirstName, member.LastName, expiresMinutes: 15);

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
            throw;
        }
    }


    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        // 1. Read refresh token from cookie
        if (Request.Cookies.TryGetValue("refreshToken", out var refreshToken))
        {
            // 2. Look up the refresh token in DB via tokenService
            var storedToken = await tokenService.GetRefreshToken(refreshToken);

            if (storedToken != null && !storedToken.Revoked)
            {
                // 3. Revoke the token
                await tokenService.RevokeAsync(storedToken);
            }
        }

        // 4. Remove cookie
        Response.Cookies.Delete("refreshToken", new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/"
        });

        return Ok(new { message = "Logged out successfully" });
    }



    private static bool VerifyPassword(Member member, string password)
    {
        if (member == null)
            return false;

        var passwordHasher = new PasswordHasher<Member>();
        var result = passwordHasher.VerifyHashedPassword(member, member.PasswordHash, password);

        return result == PasswordVerificationResult.Success;
    }
}
