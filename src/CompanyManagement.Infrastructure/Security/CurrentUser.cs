using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.Common;
using CompanyManagement.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace CompanyManagement.Infrastructure.Security;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    public ClaimsPrincipal Principal =>
        _accessor.HttpContext?.User ?? new ClaimsPrincipal(new ClaimsIdentity());

    public bool IsAuthenticated => Principal.Identity?.IsAuthenticated == true;

    public int UserId
    {
        get
        {
            var value = Principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                        ?? Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(value, out var id) ? id : 0;
        }
    }

    public UserRole Role
    {
        get
        {
            var value = Principal.FindFirst(ClaimTypes.Role)?.Value;
            return Enum.TryParse<UserRole>(value, out var role) ? role : default;
        }
    }

    public int? DepartmentId =>
        int.TryParse(Principal.FindFirst(AppClaims.DepartmentId)?.Value, out var id) ? id : null;
}
