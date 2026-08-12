using BCrypt.Net;
using CompanyManagement.Application.Abstractions;

namespace CompanyManagement.Infrastructure.Security;

public class BCryptPasswordHasher : IPasswordHasher
{
    // Work factor 12 — 2024-cü il üçün balanslı seçim (~250ms hash müddəti).
    private const int WorkFactor = 12;

    public string Hash(string password)
        => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (SaltParseException)
        {
            // Bazadakı hash korlanıbsa exception atmaq yerinə "yanlış şifrə" nəticəsi qaytarılır.
            return false;
        }
    }
}
