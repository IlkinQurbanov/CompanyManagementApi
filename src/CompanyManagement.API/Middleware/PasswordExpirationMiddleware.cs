using CompanyManagement.Application.Common;

namespace CompanyManagement.API.Middleware;

/// <summary>
/// Şifrənin müddəti bitibsə istifadəçi login ola bilir, amma şifrəni dəyişənə qədər
/// başqa heç bir endpoint-ə çıxışı yoxdur.
/// </summary>
public class PasswordExpirationMiddleware
{
    private static readonly string[] AllowedPaths =
    {
        "/api/auth/change-password",
        "/api/auth/logout",
        "/api/auth/refresh",
        "/api/auth/login",
        "/swagger"
    };

    private readonly RequestDelegate _next;

    public PasswordExpirationMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var user = context.User;
        var path = context.Request.Path.Value ?? string.Empty;

        var expired = user.Identity?.IsAuthenticated == true
                      && user.HasClaim(AppClaims.PasswordExpired, "true");

        var allowed = AllowedPaths.Any(x =>
            path.StartsWith(x, StringComparison.OrdinalIgnoreCase));

        if (expired && !allowed)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsJsonAsync(new
            {
                code = "PASSWORD_EXPIRED",
                message = "Şifrənizin müddəti bitib. Davam etmək üçün şifrənizi dəyişin."
            });

            return;
        }

        await _next(context);
    }
}
