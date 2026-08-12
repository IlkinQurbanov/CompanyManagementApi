using CompanyManagement.Application.DTOs;
using CompanyManagement.Application.Services;
using CompanyManagement.Domain.Entities;
using CompanyManagement.Domain.Enums;
using CompanyManagement.Domain.Exceptions;
using CompanyManagement.Infrastructure.Persistence;
using CompanyManagement.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CompanyManagement.UnitTests;

public class AuthServiceTests
{
    private static (AuthService Service, BCryptPasswordHasher Hasher) CreateService(TestDb db)
    {
        var hasher = new BCryptPasswordHasher();

        var service = new AuthService(
            db.Context,
            hasher,
            new TokenService(TestSetup.JwtOptions()),
            TestSetup.JwtOptions(),
            NullLogger<AuthService>.Instance);

        return (service, hasher);
    }

    private static AppUser NewUser(BCryptPasswordHasher hasher, string password = "Current#1234")
        => new()
        {
            Email = "user@company.local",
            PasswordHash = hasher.Hash(password),
            Role = UserRole.Employee,
            PasswordChangedAt = DateTime.UtcNow,
            IsActive = true
        };

    [Fact]
    public async Task Son_bir_ilde_istifade_olunmus_sifre_qebul_edilmir()
    {
        await using var db = TestDb.Create();
        var (service, hasher) = CreateService(db);

        var user = NewUser(hasher);
        user.PasswordHistory.Add(new PasswordHistory
        {
            PasswordHash = hasher.Hash("Old#Pass123"),
            CreatedAt = DateTime.UtcNow.AddMonths(-3)
        });
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ChangePasswordAsync(user.Id,
                new ChangePasswordRequest("Current#1234", "Old#Pass123", "Old#Pass123"), default));
    }

    [Fact]
    public async Task Bir_ildan_kohne_sifre_yeniden_istifade_edile_biler()
    {
        await using var db = TestDb.Create();
        var (service, hasher) = CreateService(db);

        var user = NewUser(hasher);
        user.PasswordHistory.Add(new PasswordHistory
        {
            PasswordHash = hasher.Hash("Very#Old123"),
            CreatedAt = DateTime.UtcNow.AddDays(-400)   // 365 günlük pəncərədən kənar
        });
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        await service.ChangePasswordAsync(user.Id,
            new ChangePasswordRequest("Current#1234", "Very#Old123", "Very#Old123"), default);

        var updated = await db.Context.Users.FirstAsync(u => u.Id == user.Id);
        Assert.True(hasher.Verify("Very#Old123", updated.PasswordHash));
    }

    [Fact]
    public async Task Yeni_sifre_cari_sifre_ile_eyni_ola_bilmez()
    {
        await using var db = TestDb.Create();
        var (service, hasher) = CreateService(db);

        var user = NewUser(hasher);
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ChangePasswordAsync(user.Id,
                new ChangePasswordRequest("Current#1234", "Current#1234", "Current#1234"), default));
    }

    [Fact]
    public async Task Sifre_deyisende_butun_sessiyalar_baglanir()
    {
        await using var db = TestDb.Create();
        var (service, hasher) = CreateService(db);

        var user = NewUser(hasher);
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        await service.LoginAsync(new LoginRequest("user@company.local", "Current#1234"), "127.0.0.1", default);

        await service.ChangePasswordAsync(user.Id,
            new ChangePasswordRequest("Current#1234", "Brand#New456", "Brand#New456"), default);

        var activeTokens = await db.Context.RefreshTokens
            .CountAsync(t => t.UserId == user.Id && t.RevokedAt == null);

        Assert.Equal(0, activeTokens);
    }

    [Fact]
    public async Task Bes_ugursuz_cehdden_sonra_hesab_bloklanir()
    {
        await using var db = TestDb.Create();
        var (service, hasher) = CreateService(db);

        var user = NewUser(hasher);
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var wrong = new LoginRequest("user@company.local", "Yanlis#Sifre1");

        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<AuthException>(() => service.LoginAsync(wrong, null, default));

        var locked = await db.Context.Users.FirstAsync(u => u.Id == user.Id);
        Assert.True(locked.IsLocked);

        // Düzgün şifrə ilə də bloklanma müddətində giriş mümkün deyil
        await Assert.ThrowsAsync<AuthException>(() =>
            service.LoginAsync(new LoginRequest("user@company.local", "Current#1234"), null, default));
    }

    [Fact]
    public async Task Refresh_token_bazada_aciq_saxlanilmir()
    {
        await using var db = TestDb.Create();
        var (service, hasher) = CreateService(db);

        db.Context.Users.Add(NewUser(hasher));
        await db.Context.SaveChangesAsync();

        var login = await service.LoginAsync(
            new LoginRequest("user@company.local", "Current#1234"), null, default);

        var stored = await db.Context.RefreshTokens.SingleAsync();

        Assert.NotEqual(login.RefreshToken, stored.TokenHash);
        Assert.Equal(64, stored.TokenHash.Length);   // SHA-256 hex
    }

    [Fact]
    public async Task Istifade_olunmus_refresh_token_tekrar_gelende_butun_sessiyalar_baglanir()
    {
        await using var db = TestDb.Create();
        var (service, hasher) = CreateService(db);

        var user = NewUser(hasher);
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var login = await service.LoginAsync(
            new LoginRequest("user@company.local", "Current#1234"), null, default);

        // Birinci refresh uğurludur - token rotasiya olunur
        await service.RefreshAsync(login.RefreshToken, null, default);

        // Eyni token təkrar göndərilir: ya oğurlanıb, ya təkrar sorğudur
        await Assert.ThrowsAsync<AuthException>(
            () => service.RefreshAsync(login.RefreshToken, null, default));

        var activeTokens = await db.Context.RefreshTokens
            .CountAsync(t => t.UserId == user.Id && t.RevokedAt == null);

        Assert.Equal(0, activeTokens);
    }

    [Fact]
    public void Otuz_gunden_kohne_sifre_muddeti_bitmis_sayilir()
    {
        var fresh = new AppUser { PasswordChangedAt = DateTime.UtcNow.AddDays(-10) };
        var stale = new AppUser { PasswordChangedAt = DateTime.UtcNow.AddDays(-31) };
        var firstLogin = new AppUser { PasswordChangedAt = DateTime.UtcNow, MustChangePassword = true };

        Assert.False(fresh.IsPasswordExpired());
        Assert.True(stale.IsPasswordExpired());
        Assert.True(firstLogin.IsPasswordExpired());
    }

    [Fact]
    public async Task Deaktiv_hesab_giris_ede_bilmir()
    {
        await using var db = TestDb.Create();
        var (service, hasher) = CreateService(db);

        var user = NewUser(hasher);
        user.IsActive = false;
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<AuthException>(() =>
            service.LoginAsync(new LoginRequest("user@company.local", "Current#1234"), null, default));
    }
}
