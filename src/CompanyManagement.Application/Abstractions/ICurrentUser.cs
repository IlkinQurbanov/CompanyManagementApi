using System.Security.Claims;
using CompanyManagement.Domain.Enums;

namespace CompanyManagement.Application.Abstractions;

public interface ICurrentUser
{
    int UserId { get; }
    UserRole Role { get; }
    int? DepartmentId { get; }
    bool IsAuthenticated { get; }
    ClaimsPrincipal Principal { get; }
}
