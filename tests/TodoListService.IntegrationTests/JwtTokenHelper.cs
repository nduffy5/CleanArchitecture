using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace TodoListService.IntegrationTests;

/// <summary>
/// Generates signed JWT tokens for use in integration tests.
/// The signing key, issuer, and audience must match the values configured in
/// <see cref="TodoListServiceWebApplicationFactory"/>.
/// </summary>
public static class JwtTokenHelper
{
    public const string SigningKey = "TodoListService-Integration-Test-Secret-Key-32chars!";
    public const string Issuer = "TodoListService";
    public const string Audience = "TodoListServiceApi";

    /// <summary>
    /// Creates a valid JWT bearer token for the given user ID.
    /// </summary>
    public static string GenerateToken(string userId, string? userName = null)
    {
        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Name, userName ?? userId),
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddSeconds(-1),
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
