namespace CompanyManagement.Application.Common;

public class JwtOptions
{
    public string Issuer { get; set; } = "CompanyManagement.API";
    public string Audience { get; set; } = "CompanyManagement.Client";
    public string Secret { get; set; } = null!;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
    public int PasswordMaxAgeDays { get; set; } = 30;
    public int PasswordHistoryDays { get; set; } = 365;
}
