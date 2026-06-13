using DVN.EOS.Web.Api.Models;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DVN.EOS.SharedKernel.Primitives;

namespace DVN.EOS.Web.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[AllowAnonymous]
[Produces("application/json")]
public class AuthController(
    EosDbContext db,
    IConfiguration config,
    ILogger<AuthController> logger) : ControllerBase
{
    // ─────────────────────────────────────────────
    // POST /api/v1/auth/login
    // ─────────────────────────────────────────────
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(ApiResponse<object>.Fail("VALIDATION_ERROR", "Email and password are required."));

        var user = await db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u =>
                u.NormalizedEmail == request.Email.ToUpperInvariant() &&
                !u.IsDeleted, ct);

        if (user is null)
        {
            logger.LogWarning("Login failed: user not found for email {Email}", request.Email);
            return Unauthorized(ApiResponse<object>.Fail("INVALID_CREDENTIALS",
                "Invalid email or password."));
        }

        if (user.IsLockedOut)
            return Unauthorized(ApiResponse<object>.Fail("ACCOUNT_LOCKED",
                $"Account is locked until {user.LockoutUntil:u}."));

        if (!user.IsActive)
            return Unauthorized(ApiResponse<object>.Fail("ACCOUNT_INACTIVE",
                "Account is not active. Please contact your administrator."));

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.RecordFailedLogin();
            await db.SaveChangesAsync(ct);
            return Unauthorized(ApiResponse<object>.Fail("INVALID_CREDENTIALS",
                "Invalid email or password."));
        }

        if (user.MFAEnabled)
        {
            var mfaToken = GenerateMFAToken(user.Id, user.TenantId.Value);
            logger.LogInformation("MFA required for user {UserId}", user.Id);
            return Ok(ApiResponse<LoginResponse>.Ok(new LoginResponse(
                RequiresMFA: true,
                MFAToken: mfaToken,
                AccessToken: null,
                RefreshToken: null,
                User: null)));
        }

        return await IssueTokens(user, ct);
    }

    // ─────────────────────────────────────────────
    // POST /api/v1/auth/mfa/verify
    // ─────────────────────────────────────────────
    [HttpPost("mfa/verify")]
    public async Task<IActionResult> VerifyMFA([FromBody] MFAVerifyRequest request, CancellationToken ct)
    {
        if (!ValidateMFAToken(request.MFAToken, out var userId, out var tenantId))
            return Unauthorized(ApiResponse<object>.Fail("INVALID_MFA_TOKEN", "MFA token is invalid or expired."));

        var user = await db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, ct);

        if (user is null)
            return Unauthorized(ApiResponse<object>.Fail("USER_NOT_FOUND", "User not found."));

        if (!user.MFAEnabled || string.IsNullOrEmpty(user.MFATOTPSecret))
            return Unauthorized(ApiResponse<object>.Fail("MFA_NOT_ENROLLED", "MFA is not enrolled."));

        // Verify TOTP
        var totp = new Google.Authenticator.TwoFactorAuthenticator();
        bool valid = totp.ValidateTwoFactorPIN(user.MFATOTPSecret, request.Code, false);

        if (!valid)
        {
            // Check backup codes
            var backupCode = await db.MFABackupCodes
                .FirstOrDefaultAsync(bc => bc.UserId == userId && !bc.IsUsed, ct);
            if (backupCode is not null && BCrypt.Net.BCrypt.Verify(request.Code, backupCode.CodeHash))
            {
                backupCode.MarkUsed();
                await db.SaveChangesAsync(ct);
            }
            else
            {
                return Unauthorized(ApiResponse<object>.Fail("INVALID_MFA_CODE", "Invalid MFA code."));
            }
        }

        return await IssueTokens(user, ct);
    }

    // ─────────────────────────────────────────────
    // POST /api/v1/auth/refresh
    // ─────────────────────────────────────────────
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var tokenHash = HashToken(request.RefreshToken);

        var session = await db.UserSessions
            .FirstOrDefaultAsync(s => s.RefreshTokenHash == tokenHash && !s.IsRevoked, ct);

        if (session is null || !session.IsValid)
            return Unauthorized(ApiResponse<object>.Fail("INVALID_REFRESH_TOKEN",
                "Refresh token is invalid or expired."));

        var user = await db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == session.UserId && u.IsActive && !u.IsDeleted, ct);

        if (user is null)
            return Unauthorized(ApiResponse<object>.Fail("USER_NOT_FOUND", "User not found."));

        var newRefreshToken = GenerateSecureToken();
        session.RotateToken(HashToken(newRefreshToken));
        await db.SaveChangesAsync(ct);

        var accessToken = await GenerateAccessToken(user, ct);
        return Ok(ApiResponse<TokenResponse>.Ok(new TokenResponse(accessToken, newRefreshToken)));
    }

    // ─────────────────────────────────────────────
    // POST /api/v1/auth/logout
    // ─────────────────────────────────────────────
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest? request, CancellationToken ct)
    {
        // Revoke JWT refresh token session if provided
        if (request?.RefreshToken is not null)
        {
            var tokenHash = HashToken(request.RefreshToken);
            var session = await db.UserSessions
                .FirstOrDefaultAsync(s => s.RefreshTokenHash == tokenHash, ct);
            if (session is not null)
            {
                session.Revoke();
                await db.SaveChangesAsync(ct);
            }
        }

        // Always sign out of cookie auth (for Razor Pages users)
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        // If it's a browser page request, redirect to login
        if (!Request.Path.StartsWithSegments("/api"))
            return Redirect("/auth/login");

        return NoContent();
    }

    // ─────────────────────────────────────────────
    // POST /api/v1/auth/password/forgot
    // ─────────────────────────────────────────────
    [HttpPost("password/forgot")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        // Always return 200 to prevent email enumeration
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.NormalizedEmail == request.Email.ToUpperInvariant() &&
                                      u.IsActive && !u.IsDeleted, ct);
        if (user is not null)
        {
            // TODO: Generate reset token, store, send email
            logger.LogInformation("Password reset requested for user {UserId}", user.Id);
        }
        return Ok(ApiResponse<object>.Ok(new { message = "If the email exists, a reset link has been sent." }));
    }

    // ─────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────
    private async Task<IActionResult> IssueTokens(DVN.EOS.IAM.Domain.User user, CancellationToken ct)
    {
        user.RecordSuccessfulLogin(HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

        var accessToken = await GenerateAccessToken(user, ct);
        var refreshToken = GenerateSecureToken();

        var session = DVN.EOS.IAM.Domain.UserSession.Create(
            userId: user.Id,
            tenantId: user.TenantId,
            refreshTokenHash: HashToken(refreshToken),
            deviceInfo: Request.Headers.UserAgent.FirstOrDefault(),
            ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString(),
            userAgent: Request.Headers.UserAgent.FirstOrDefault());

        db.UserSessions.Add(session);
        await db.SaveChangesAsync(ct);

        // ── Issue auth cookie — minimal claims only (roles, not permissions) ──
        // Permissions are NOT stored in the cookie to keep it small (~1KB vs 14KB)
        // HasPermission() in CurrentUserService loads permissions from DB at request time
        var roleIds = user.UserRoles.Select(ur => ur.RoleId).ToList();
        var roles = await db.Roles
            .Where(r => roleIds.Contains(r.Id) && r.IsActive && !r.IsDeleted)
            .ToListAsync(ct);

        var roleCodes = roles.Select(r => r.RoleCode).Distinct().ToList();
        var bypassDataScope = roles.Any(r => r.BypassDataScope);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new("tenant_id", user.TenantId.Value.ToString()),
            new("sub", user.Id.ToString()),
            new("bypass_data_scope", bypassDataScope.ToString().ToLower())
        };
        claims.AddRange(roleCodes.Select(r => new Claim(ClaimTypes.Role, r)));
        // Permissions resolved on-demand — see CurrentUserService.HasPermission()

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8),
            AllowRefresh = true
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            authProperties);

        logger.LogInformation("User {UserId} logged in successfully — cookie + JWT issued", user.Id);

        return Ok(ApiResponse<LoginResponse>.Ok(new LoginResponse(
            RequiresMFA: false,
            MFAToken: null,
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            User: new UserSummary(
                user.Id,
                user.FullName,
                user.Email,
                user.TenantId.Value,
                user.UserRoles.Select(r => r.RoleId).ToList()))));
    }

    private async Task<string> GenerateAccessToken(DVN.EOS.IAM.Domain.User user, CancellationToken ct)
    {
        var jwtKey = config["Jwt:Key"]
            ?? throw new InvalidOperationException("JWT key is not configured.");
        var jwtIssuer = config["Jwt:Issuer"] ?? "dvn-eos";
        var jwtAudience = config["Jwt:Audience"] ?? "dvn-eos";

        // Load roles with their permission codes
        var roleIds = user.UserRoles.Select(ur => ur.RoleId).ToList();
        var roles = await db.Roles
            .Where(r => roleIds.Contains(r.Id) && r.IsActive && !r.IsDeleted)
            .Include(r => r.Permissions)
            .ToListAsync(ct);

        var roleCodes = roles.Select(r => r.RoleCode).Distinct().ToList();
        var permissionIds = roles.SelectMany(r => r.Permissions.Select(p => p.PermissionId)).Distinct().ToList();
        var permissions = await db.Permissions
            .Where(p => permissionIds.Contains(p.Id))
            .Select(p => p.PermissionCode)
            .Distinct()
            .ToListAsync(ct);

        var bypassDataScope = roles.Any(r => r.BypassDataScope);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new("tenant_id", user.TenantId.Value.ToString()),
            new("bypass_data_scope", bypassDataScope.ToString().ToLower()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        claims.AddRange(roleCodes.Select(r => new Claim(ClaimTypes.Role, r)));
        claims.AddRange(permissions.Select(p => new Claim("permission", p)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string GenerateMFAToken(Guid userId, Guid tenantId)
    {
        var jwtKey = config["Jwt:Key"] ?? throw new InvalidOperationException("JWT key is not configured.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims: new[]
            {
                new Claim("mfa_user_id", userId.ToString()),
                new Claim("mfa_tenant_id", tenantId.ToString()),
                new Claim("mfa_purpose", "mfa_verification")
            },
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private bool ValidateMFAToken(string token, out Guid userId, out Guid tenantId)
    {
        userId = Guid.Empty;
        tenantId = Guid.Empty;
        try
        {
            var jwtKey = config["Jwt:Key"];
            if (string.IsNullOrEmpty(jwtKey)) return false;
            var handler = new JwtSecurityTokenHandler();
            var principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero
            }, out _);

            var purpose = principal.FindFirstValue("mfa_purpose");
            if (purpose != "mfa_verification") return false;

            userId = Guid.Parse(principal.FindFirstValue("mfa_user_id")!);
            tenantId = Guid.Parse(principal.FindFirstValue("mfa_tenant_id")!);
            return true;
        }
        catch { return false; }
    }

    private static string GenerateSecureToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');

    private static string HashToken(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(hash);
    }
}

// ─────────────────────────────────────────────
// Request/Response DTOs
// ─────────────────────────────────────────────
public record LoginRequest(string Email, string Password);
public record MFAVerifyRequest(string MFAToken, string Code);
public record RefreshRequest(string RefreshToken);
public record ForgotPasswordRequest(string Email);

public record LoginResponse(
    bool RequiresMFA,
    string? MFAToken,
    string? AccessToken,
    string? RefreshToken,
    UserSummary? User);

public record TokenResponse(string AccessToken, string RefreshToken);

public record UserSummary(
    Guid UserId,
    string FullName,
    string Email,
    Guid TenantId,
    List<Guid> RoleIds);
