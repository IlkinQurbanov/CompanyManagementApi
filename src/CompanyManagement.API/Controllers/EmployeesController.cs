using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.Common;
using CompanyManagement.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompanyManagement.API.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize]
[Produces("application/json")]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employees;

    public EmployeesController(IEmployeeService employees) => _employees = employees;

    /// <summary>Səhifələnmiş işçi siyahısı. Sorğu istifadəçinin roluna görə məhdudlaşdırılır.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    [ProducesResponseType(typeof(PagedResult<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] EmployeeQueryParameters parameters, CancellationToken ct)
        => Ok(await _employees.GetPagedAsync(parameters, ct));

    /// <summary>İşçinin öz məlumatı.</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe(CancellationToken ct)
        => Ok(await _employees.GetMeAsync(ct));

    /// <summary>Bir işçinin məlumatı. Rəhbər yalnız öz departamentindəki işçini görür.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await _employees.GetByIdAsync(id, ct));

    /// <summary>Yeni işçi. Rəhbər yalnız öz departamentinə əlavə edə bilər.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeRequest request, CancellationToken ct)
    {
        var created = await _employees.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>İşçi məlumatlarının redaktəsi (maaş daxil) — yalnız admin.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id, [FromBody] UpdateEmployeeRequest request, CancellationToken ct)
        => Ok(await _employees.UpdateAsync(id, request, ct));

    /// <summary>Aktiv / deaktiv. İşçi qeydi silinmir — ödəniş tarixçəsi qorunur.</summary>
    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(
        int id, [FromBody] ChangeEmployeeStatusRequest request, CancellationToken ct)
        => Ok(await _employees.ChangeStatusAsync(id, request.IsActive, ct));
}
