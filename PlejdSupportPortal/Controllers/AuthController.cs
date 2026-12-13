using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PlejdSupportPortal.Data;
using PlejdSupportPortal.DTOs;
using PlejdSupportPortal.Models;

namespace PlejdSupportPortal.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.Company)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

        if (user is null)
            return Unauthorized(new { message = "Felaktig e-post eller lösenord." });

        if (!user.IsActive)
            return StatusCode(403, new { message = "Kontot är inaktiverat. Kontakta administratör." });

        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > DateTime.UtcNow)
        {
            var minsLeft = Math.Ceiling((user.LockoutEndUtc.Value - DateTime.UtcNow).TotalMinutes);
            return StatusCode(423, new { message = $"Kontot är tillfälligt låst efter för många misslyckade försök. Försök igen om {minsLeft} min." });
        }

        var incomingHash = DbInitializer.HashPassword(req.Password);
        if (user.PasswordHash != incomingHash)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                user.LockoutEndUtc = DateTime.UtcNow.AddMinutes(15);
                await _db.SaveChangesAsync();
                return StatusCode(423, new { message = "Kontot har låsts i 15 minuter efter 5 misslyckade inloggningsförsök." });
            }

            await _db.SaveChangesAsync();
            return Unauthorized(new { message = $"Felaktig e-post eller lösenord. ({5 - user.FailedLoginAttempts} försök kvar före låsning)" });
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        await _db.SaveChangesAsync();

        var token = GenerateJwt(user);
        return Ok(new LoginResponse(
            token,
            user.Id,
            user.FullName,
            user.Email,
            user.Role,
            user.CompanyId,
            user.Company?.Name
        ));
    }

    private string GenerateJwt(ApplicationUser user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        if (user.CompanyId.HasValue)
            claims.Add(new Claim("CompanyId", user.CompanyId.Value.ToString()));

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}