using CompanyManagement.Domain.Enums;

namespace CompanyManagement.Domain.Entities;

public class AppUser
{
    public int Id { get; set; }
    public string Email { get; set; } = null!;         // unikal
    public string PasswordHash { get; set; } = null!;
    public UserRole Role { get; set; }

    // Yalnız DepartmentManager rolu üçün doldurulur.
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public DateTime PasswordChangedAt { get; set; }
    public bool MustChangePassword { get; set; }       // ilk giriş üçün
    public bool IsActive { get; set; } = true;
    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntil { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<PasswordHistory> PasswordHistory { get; set; }
        = new List<PasswordHistory>();

    // 30 günlük qayda burada, bir yerdə saxlanılır.
    public bool IsPasswordExpired(int maxAgeDays = 30)
        => MustChangePassword || PasswordChangedAt.AddDays(maxAgeDays) <= DateTime.UtcNow;

    public bool IsLocked => LockedUntil is not null && LockedUntil > DateTime.UtcNow;
}
