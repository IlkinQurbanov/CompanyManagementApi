using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.Common;
using CompanyManagement.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CompanyManagement.Infrastructure.Security;

public class TokenService : ITokenService
{
    private readonly JwtOptions _jwt;

    public TokenService(IOptions<JwtOptions> jwt) => _jwt = jwt.Value;

    public string CreateAccessToken(AppUser user)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        // Rəhbərin departamenti token-in içindədir — hər sorğuda bazaya baxılmır.
        if (user.DepartmentId.HasValue)
            claims.Add(new Claim(AppClaims.DepartmentId, user.DepartmentId.Value.ToString()));

        if (user.IsPasswordExpired(_jwt.PasswordMaxAgeDays))
            claims.Add(new Claim(AppClaims.PasswordExpired, "true"));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Secret));

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(_jwt.AccessTokenMinutes),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public (string PlainToken, string Hash, DateTime ExpiresAt) CreateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var plain = Convert.ToBase64String(bytes);

        return (plain, Sha256(plain), DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays));
    }

    public string HashToken(string token) => Sha256(token);

    /// <summary>Refresh token bazada açıq yox, hash şəklində saxlanılır.</summary>
    public static string Sha256(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
