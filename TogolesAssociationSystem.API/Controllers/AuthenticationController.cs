using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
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
            SameSite = SameSiteMode.Strict,
            Expires = expireAt
        });
        var accessToken = await tokenService.CreateToken(member.Id, member.Email, expiresMinutes: 15);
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
        //var member = await dbContext.Members.FindAsync(storedToken.UserId);
        var member = await memberService.GetMemberByIdAsync(storedToken.UserId);
        if (member == null)
        {
            return Unauthorized(new { message = "User not found" });
        }
        //
        // 🔒 Revoke the old refresh token
        await tokenService.RevokeAsync(storedToken);

        // 🔑 Issue a new refresh token
        (string newRefreshToken, DateTime newExpireAt) = await tokenService.StoreRefreshToken(member.Email);

        Response.Cookies.Append("refreshToken", newRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = newExpireAt
        });

        // 🎟 Issue a new access token
        var newAccessToken = await tokenService.CreateToken(member.Id, member.Email, expiresMinutes: 15);

        return Ok(new { accessToken = newAccessToken });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] MemberToAdd req)
    {
        if (req == null || string.IsNullOrEmpty(req.Email) || string.IsNullOrEmpty(req.Password))
            return BadRequest("Invalid registration request");

        // Check if user already exists
        var memberExists = await memberService.GetMemberByEmail(req.Email);
        if (memberExists != null)
            return Conflict("User already exists");

        // Hash the password
        var passwordHasher = new PasswordHasher<Member>();
        //var member = new Member
        //{
        //    Email = req.Email,
        //    FirstName = req.Password,
        //    LastName = req.LastName,
        //    IsAdmin = false
        //};
        var member = mapper.Map<Member>(req);

        member.PasswordHash = passwordHasher.HashPassword(member, req.Password);

        
        await memberService.CreateMember(member);

        return Ok("User registered successfully");
    }



    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        //if (Request.Cookies.TryGetValue("refreshToken", out var refreshToken))
        //{
        //    var hashed = Hash(refreshToken);
        //    var rt = await _db.RefreshTokens.SingleOrDefaultAsync(r => r.TokenHash == hashed && !r.Revoked);
        //    if (rt != null) { rt.Revoked = true; await _db.SaveChangesAsync(); }
        //}

        // Remove cookie
        Response.Cookies.Delete("refreshToken");
        return Ok();
    }

    // helpers
    //private string GenerateSecureToken(Member member)
    //{
    //    //var bytes = RandomNumberGenerator.GetBytes(64);
    //    //return Convert.ToBase64String(bytes);
    //    var secretForKey = _configuration["Authentication:SecretForKey"];
    //    //if (string.IsNullOrEmpty(secretForKey))
    //    //{
    //    //    return StatusCode(500, "Authentication secret key is not configured.");
    //    //}
    //    var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretForKey));

    //    var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

    //    var claimsForToken = new[]
    //    {
    //        new System.Security.Claims.Claim("sub", member.Id.ToString()),
    //        new System.Security.Claims.Claim("given_name", member.FirstName),
    //        new System.Security.Claims.Claim("family_name", member.LastName),
    //        new System.Security.Claims.Claim("city", member.City)
    //    };

    //    var jwtSecurityToken = new JwtSecurityToken(
    //        issuer: _configuration["Authentication:Issuer"],
    //        audience: _configuration["Authentication:Audience"],
    //        claims: claimsForToken,
    //        notBefore: DateTime.UtcNow,
    //        expires: DateTime.UtcNow.AddMinutes(60),
    //        signingCredentials: signingCredentials);

    //    var tokenToReturn = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);

    //    return tokenToReturn;
    //}

    //private static string Hash(string value)
    //{
    //    var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
    //    return Convert.ToHexString(bytes);
    //}

    private static bool VerifyPassword(Member member, string password)
    {
        if (member == null)
            return false;

        var passwordHasher = new PasswordHasher<Member>();
        var result = passwordHasher.VerifyHashedPassword(member, member.PasswordHash, password);

        return result == PasswordVerificationResult.Success;
    }
    //private Member ValidateUserCredentials(string email, string password)
    //{
    //    var user = new Member
    //    {
    //        Email =  email,
    //        FirstName = "John",
    //        LastName = "Doe",
    //        IsAdmin = false,
    //    };
    //    return user;
    //}
}
