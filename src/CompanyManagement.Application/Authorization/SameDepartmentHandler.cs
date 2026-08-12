using CompanyManagement.Application.Common;
using CompanyManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace CompanyManagement.Application.Authorization;

public class SameDepartmentRequirement : IAuthorizationRequirement { }

// Resource-based handler: yoxlanılan dəyər departamentin Id-sidir.
public class SameDepartmentHandler : AuthorizationHandler<SameDepartmentRequirement, int>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SameDepartmentRequirement requirement,
        int departmentId)
    {
        if (context.User.IsInRole(nameof(UserRole.Admin)))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (context.User.IsInRole(nameof(UserRole.DepartmentManager)))
        {
            var claim = context.User.FindFirst(AppClaims.DepartmentId)?.Value;
            if (int.TryParse(claim, out var own) && own == departmentId)
                context.Succeed(requirement);
        }

        return Task.CompletedTask; // Succeed çağırılmayıbsa - 403
    }
}
