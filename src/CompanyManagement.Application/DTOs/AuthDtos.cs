using System.ComponentModel.DataAnnotations;

namespace CompanyManagement.Application.DTOs;

public record LoginRequest(
    [Required(ErrorMessage = "Email boş ola bilməz.")]
    [EmailAddress(ErrorMessage = "Email formatı düzgün deyil.")]
    [MaxLength(150, ErrorMessage = "Uzunluq 150 simvoldan çox ola bilməz.")]
    string Email,

    [Required(ErrorMessage = "Şifrə boş ola bilməz.")]
    [MaxLength(72, ErrorMessage = "Uzunluq 72 simvoldan çox ola bilməz.")]
    string Password);

public record RefreshRequest(
    [Required(ErrorMessage = "Refresh token boş ola bilməz.")]
    [MaxLength(128, ErrorMessage = "Uzunluq 128 simvoldan çox ola bilməz.")]
    string RefreshToken);

public record LogoutRequest(
    [Required(ErrorMessage = "Refresh token boş ola bilməz.")]
    [MaxLength(128, ErrorMessage = "Uzunluq 128 simvoldan çox ola bilməz.")]
    string RefreshToken);

public record ChangePasswordRequest(
    [Required(ErrorMessage = "Cari şifrə boş ola bilməz.")]
    string CurrentPassword,

    [Required(ErrorMessage = "Yeni şifrə boş ola bilməz.")]
    [StringLength(72, MinimumLength = 8, ErrorMessage = "Şifrə 8-72 simvol aralığında olmalıdır.")]
    string NewPassword,

    // Compare yalnız property-yə qoyula bilir; uyğunluq ChangePasswordRequestValidator-da yoxlanır.
    [Required(ErrorMessage = "Təkrar şifrə boş ola bilməz.")]
    string ConfirmPassword);

public class AuthResponse
{
    public string AccessToken { get; set; } = null!;
    public string RefreshToken { get; set; } = null!;
    public string Role { get; set; } = null!;
    public bool PasswordExpired { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTime PasswordExpiresAt { get; set; }
}
