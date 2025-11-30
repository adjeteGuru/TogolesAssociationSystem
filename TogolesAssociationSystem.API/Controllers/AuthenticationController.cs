using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.Domain.Interfaces;


namespace TogoleseSolidarity.API.Controllers;


[ApiController]
[Route("api/authentication")]
public class AuthenticationController : ControllerBase
{
    private readonly IMemberService memberService;
    //private readonly IJwtFactory _jwtFactory; // create short-lived JWTs
    private readonly ITokenService tokenService;

    public AuthenticationController(IMemberService memberService, ITokenService tokenService)
    {
        this.memberService = memberService;
        this.tokenService = tokenService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (req == null)
            return Unauthorized();

        // Get member by email (or username if that's the intent)
        var member = await memberService.GetMemberByEmail(req.Email);
        if (member == null || !VerifyPassword(req.Email, req.Password))
            return Unauthorized();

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
        //if (!Request.Cookies.TryGetValue("refreshToken", out var refreshToken))
        //    return Unauthorized();

        //var hashed = Hash(refreshToken);
        //var rt = await _db.RefreshTokens.Include(r => r.User)
        //            .SingleOrDefaultAsync(r => r.TokenHash == hashed && !r.Revoked);

        //if (rt == null || rt.ExpiresAt <= DateTime.UtcNow)
        //    return Unauthorized();

        //// rotate: revoke old, insert new
        //rt.Revoked = true;
        //var newRefreshToken = GenerateSecureToken();
        //var newRt = new RefreshToken(default, default, default, default, default)
        //{
        //    UserId = rt.UserId,
        //    TokenHash = Hash(newRefreshToken),
        //    ExpiresAt = DateTime.UtcNow.AddDays(30),
        //    CreatedAt = DateTime.UtcNow
        //};
        //_db.RefreshTokens.Add(newRt);
        //await _db.SaveChangesAsync();

        //// set new cookie
        //Response.Cookies.Append("refreshToken", newRefreshToken, new CookieOptions
        //{
        //    HttpOnly = true,
        //    Secure = true,
        //    SameSite = SameSiteMode.Strict,
        //    Expires = newRt.ExpiresAt
        //});

        //var accessToken = _jwtFactory.CreateToken(rt.UserId, rt.User.Username, expiresMinutes: 15);
        return Ok(new { /*accessToken*/ });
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

    private bool VerifyPassword(string email, string password)
    {
        /* verify hashed pwd */
        return true;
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
