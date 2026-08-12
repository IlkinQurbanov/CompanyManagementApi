using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.Common;
using CompanyManagement.Application.DTOs;
using CompanyManagement.Domain.Entities;
using CompanyManagement.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyManagement.Application.Services;

public class AuthService : IAuthService
{
    private const int MaxFailedAttempts = 5;
    private const int LockMinutes = 15;

    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly JwtOptions _jwt;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IAppDbContext db,
        IPasswordHasher hasher,
        ITokenService tokens,
        IOptions<JwtOptions> jwt,
        ILogger<AuthService> logger)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _jwt = jwt.Value;
        _logger = logger;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ip, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email, ct);

        // Hesabın mövcud olub-olmadığını bildirməmək üçün hər iki halda eyni mesaj qaytarılır.
        if (user is null || !user.IsActive)
            throw new AuthException("Email və ya şifrə yanlışdır.");

        if (user.IsLocked)
            throw new AuthException("Hesab müvəqqəti bloklanıb, bir qədər sonra cəhd edin.");

        if (!_hasher.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginCount++;

            if (user.FailedLoginCount >= MaxFailedAttempts)
            {
                user.LockedUntil = DateTime.UtcNow.AddMinutes(LockMinutes);
                user.FailedLoginCount = 0;
                _logger.LogWarning("Hesab bloklandı. UserId: {UserId}, IP: {Ip}", user.Id, ip);
            }

            await _db.SaveChangesAsync(ct);
            throw new AuthException("Email və ya şifrə yanlışdır.");
        }

        user.FailedLoginCount = 0;
        user.LockedUntil = null;

        var (plain, hash, expires) = _tokens.CreateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = hash,
            ExpiresAt = expires,
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ip
        });

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Uğurlu giriş. UserId: {UserId}", user.Id);

        return new AuthResponse
        {
            AccessToken = _tokens.CreateAccessToken(user),
            RefreshToken = plain,
            Role = user.Role.ToString(),
            PasswordExpired = user.IsPasswordExpired(_jwt.PasswordMaxAgeDays),
            MustChangePassword = user.MustChangePassword,
            PasswordExpiresAt = user.PasswordChangedAt.AddDays(_jwt.PasswordMaxAgeDays)
        };
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, string? ip, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new AuthException("Refresh token etibarsızdır.");

        var hash = _tokens.HashToken(refreshToken);

        var stored = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new AuthException("Refresh token etibarsızdır.");

        // Ləğv olunmuş token təkrar gəlibsə — ya oğurlanıb, ya təkrar sorğudur.
        // Ən təhlükəsiz davranış: bütün sessiyaları bağlamaq.
        if (stored.RevokedAt is not null)
        {
            await RevokeAllTokensAsync(stored.UserId, ct);
            await _db.SaveChangesAsync(ct);

            _logger.LogWarning(
                "İstifadə olunmuş refresh token təkrar göndərildi. UserId: {UserId}, IP: {Ip}",
                stored.UserId, ip);

            throw new AuthException("Sessiya bağlanıb, yenidən daxil olun.");
        }

        if (!stored.IsActive || !stored.User.IsActive)
            throw new AuthException("Refresh token etibarsızdır.");

        var (plain, newHash, expires) = _tokens.CreateRefreshToken();

        stored.RevokedAt = DateTime.UtcNow;
        stored.ReplacedByTokenHash = newHash;

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = stored.UserId,
            TokenHash = newHash,
            ExpiresAt = expires,
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ip
        });

        await _db.SaveChangesAsync(ct);

        return new AuthResponse
        {
            AccessToken = _tokens.CreateAccessToken(stored.User),
            RefreshToken = plain,
            Role = stored.User.Role.ToString(),
            PasswordExpired = stored.User.IsPasswordExpired(_jwt.PasswordMaxAgeDays),
            MustChangePassword = stored.User.MustChangePassword,
            PasswordExpiresAt = stored.User.PasswordChangedAt.AddDays(_jwt.PasswordMaxAgeDays)
        };
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequest req, CancellationToken ct)
    {
        var user = await _db.Users
            .Include(u => u.PasswordHistory)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("İstifadəçi tapılmadı.");

        if (!_hasher.Verify(req.CurrentPassword, user.PasswordHash))
            throw new ValidationException("Cari şifrə yanlışdır.");

        if (req.CurrentPassword == req.NewPassword)
            throw new ValidationException("Yeni şifrə cari şifrə ilə eyni ola bilməz.");

        // Son 1 il ərzində istifadə olunmuş şifrələr.
        // BCrypt hər dəfə fərqli salt işlətdiyi üçün hash-ləri sətir kimi müqayisə etmək olmur.
        var since = DateTime.UtcNow.AddDays(-_jwt.PasswordHistoryDays);
        var recent = user.PasswordHistory.Where(h => h.CreatedAt >= since).ToList();

        if (recent.Any(h => _hasher.Verify(req.NewPassword, h.PasswordHash)))
            throw new ValidationException(
                "Bu şifrə son bir il ərzində istifadə olunub. Başqa şifrə seçin.");

        var newHash = _hasher.Hash(req.NewPassword);

        // Köhnə şifrə tarixçəyə yazılır.
        _db.PasswordHistory.Add(new PasswordHistory
        {
            UserId = user.Id,
            PasswordHash = user.PasswordHash,
            CreatedAt = user.PasswordChangedAt == default ? DateTime.UtcNow : user.PasswordChangedAt
        });

        user.PasswordHash = newHash;
        user.PasswordChangedAt = DateTime.UtcNow;
        user.MustChangePassword = false;

        // Şifrə dəyişəndə bütün açıq sessiyalar bağlanır.
        await RevokeAllTokensAsync(user.Id, ct);

        // Bir ildən köhnə tarixçə sətirləri artıq lazım deyil.
        var obsolete = user.PasswordHistory.Where(h => h.CreatedAt < since).ToList();
        if (obsolete.Count > 0)
            _db.PasswordHistory.RemoveRange(obsolete);

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Şifrə dəyişdirildi. UserId: {UserId}", user.Id);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;

        var hash = _tokens.HashToken(refreshToken);

        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null || stored.RevokedAt is not null) return;

        stored.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Çıxış edildi. UserId: {UserId}", stored.UserId);
    }

    private async Task RevokeAllTokensAsync(int userId, CancellationToken ct)
    {
        var active = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var token in active)
            token.RevokedAt = DateTime.UtcNow;
    }
}
