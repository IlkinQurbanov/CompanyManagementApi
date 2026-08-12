using CompanyManagement.Domain.Entities;

namespace CompanyManagement.Application.Abstractions;

public interface ITokenService
{
    string CreateAccessToken(AppUser user);

    /// <summary>Açıq token istifadəçiyə verilir, hash bazada saxlanılır.</summary>
    (string PlainToken, string Hash, DateTime ExpiresAt) CreateRefreshToken();

    string HashToken(string token);
}
