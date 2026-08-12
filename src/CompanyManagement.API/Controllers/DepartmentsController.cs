using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.Common;
using CompanyManagement.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompanyManagement.API.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize]
[Produces("application/json")]
public class DepartmentsController : ControllerBase
{
    private readonly IDepartmentService _departments;

    public DepartmentsController(IDepartmentService departments) => _departments = departments;

    /// <summary>Departament siyahısı. Rəhbər yalnız öz departamentini görür.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    [ProducesResponseType(typeof(IEnumerable<DepartmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _departments.GetAllAsync(ct));

    /// <summary>Bir departamentin məlumatı.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    [ProducesResponseType(typeof(DepartmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await _departments.GetByIdAsync(id, ct));

    /// <summary>Departamentin işçiləri. Rəhbər üçün yalnız öz departamenti.</summary>
    [HttpGet("{id:int}/employees")]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    [ProducesResponseType(typeof(IEnumerable<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEmployees(int id, CancellationToken ct)
        => Ok(await _departments.GetEmployeesAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(DepartmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateDepartmentRequest request, CancellationToken ct)
    {
        var created = await _departments.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Departamentin adı və təsviri.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(DepartmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id, [FromBody] UpdateDepartmentRequest request, CancellationToken ct)
        => Ok(await _departments.UpdateAsync(id, request, ct));

    /// <summary>Fiziki silmə yoxdur — departament deaktiv edilir.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
    {
        await _departments.DeactivateAsync(id, ct);
        return NoContent();
    }
}
