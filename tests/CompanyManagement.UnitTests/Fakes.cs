using System.Security.Claims;
using AutoMapper;
using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.Authorization;
using CompanyManagement.Application.Common;
using CompanyManagement.Application.Mapping;
using CompanyManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace CompanyManagement.UnitTests;

public static class TestSetup
{
    public static readonly JwtOptions Jwt = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        Secret = "test-secret-key-with-at-least-32-bytes!!",
        AccessTokenMinutes = 15,
        RefreshTokenDays = 7,
        PasswordMaxAgeDays = 30,
        PasswordHistoryDays = 365
    };

    public static IOptions<JwtOptions> JwtOptions() => Options.Create(Jwt);

    /// <summary>Real profillərlə mapper - mapping səhvləri testlərdə də üzə çıxır.</summary>
    public static IMapper Mapper()
        => new MapperConfiguration(cfg => cfg.AddMaps(typeof(EmployeeProfile).Assembly))
            .CreateMapper();
}

public class FakeCurrentUser : ICurrentUser
{
    public FakeCurrentUser(int userId, UserRole role, int? departmentId = null)
    {
        UserId = userId;
        Role = role;
        DepartmentId = departmentId;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, role.ToString())
        };

        if (departmentId is not null)
            claims.Add(new Claim(AppClaims.DepartmentId, departmentId.Value.ToString()));

        Principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    public int UserId { get; }
    public UserRole Role { get; }
    public int? DepartmentId { get; }
    public ClaimsPrincipal Principal { get; }
    public bool IsAuthenticated => true;

    public static FakeCurrentUser Admin(int id = 1) => new(id, UserRole.Admin);

    public static FakeCurrentUser Manager(int id, int departmentId)
        => new(id, UserRole.DepartmentManager, departmentId);

    public static FakeCurrentUser Employee(int id) => new(id, UserRole.Employee);
}

/// <summary>
/// Real SameDepartmentHandler-i sadə IAuthorizationService arxasında işlədir -
/// beləliklə avtorizasiya məntiqi testdə də əsl kodla yoxlanılır, mock ilə yox.
/// </summary>
public class FakeAuthorizationService : IAuthorizationService
{
    private readonly IAuthorizationHandler _handler = new SameDepartmentHandler();

    public async Task<AuthorizationResult> AuthorizeAsync(
        ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements)
    {
        var context = new AuthorizationHandlerContext(requirements.ToList(), user, resource);
        await _handler.HandleAsync(context);

        return context.HasSucceeded ? AuthorizationResult.Success() : AuthorizationResult.Failed();
    }

    public Task<AuthorizationResult> AuthorizeAsync(
        ClaimsPrincipal user, object? resource, string policyName)
        => AuthorizeAsync(user, resource, new IAuthorizationRequirement[] { new SameDepartmentRequirement() });
}
