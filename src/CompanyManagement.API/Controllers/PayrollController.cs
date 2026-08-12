using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.Common;
using CompanyManagement.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompanyManagement.API.Controllers;

[ApiController]
[Route("api/payroll")]
[Authorize(Policy = Policies.AdminOnly)]
[Produces("application/json")]
public class PayrollController : ControllerBase
{
    private readonly IPayrollService _payroll;

    public PayrollController(IPayrollService payroll) => _payroll = payroll;

    /// <summary>Cari və ya göstərilən ay üzrə bütün aktiv işçilərə maaş ödənişi.</summary>
    [HttpPost("run")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(PayrollRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Run(
        [FromBody] RunPayrollRequest request, CancellationToken ct)
    {
        var year = request.Year ?? DateTime.UtcNow.Year;
        var month = request.Month ?? DateTime.UtcNow.Month;

        return Ok(await _payroll.ExecuteMonthlyPayrollAsync(year, month, ct));
    }

    /// <summary>Ödəniş tarixçəsi.</summary>
    [HttpGet("runs")]
    [ProducesResponseType(typeof(IEnumerable<PayrollRunDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetRuns([FromQuery] int? year, CancellationToken ct)
        => Ok(await _payroll.GetRunsAsync(year, ct));

    /// <summary>Bir ödəniş əməliyyatının işçi üzrə detalları.</summary>
    [HttpGet("runs/{id:int}/payments")]
    [ProducesResponseType(typeof(IEnumerable<SalaryPaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPayments(int id, CancellationToken ct)
        => Ok(await _payroll.GetPaymentsAsync(id, ct));
}
