using CompanyManagement.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using ValidationException = CompanyManagement.Domain.Exceptions.ValidationException;

namespace CompanyManagement.API.Middleware;

/// <summary>
/// Hər kontrollerdə try/catch yazmaq əvəzinə bütün exception-lar
/// bir yerdə uyğun HTTP status koduna çevrilir.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var (status, message) = ex switch
            {
                ValidationException                  => (StatusCodes.Status400BadRequest, ex.Message),
                FluentValidation.ValidationException => (StatusCodes.Status400BadRequest, ex.Message),
                AuthException                        => (StatusCodes.Status401Unauthorized, ex.Message),
                ForbiddenException                   => (StatusCodes.Status403Forbidden, ex.Message),
                NotFoundException                    => (StatusCodes.Status404NotFound, ex.Message),
                ConflictException                    => (StatusCodes.Status409Conflict, ex.Message),
                _                                    => (StatusCodes.Status500InternalServerError,
                                                          "Gözlənilməz xəta baş verdi.")
            };

            if (status == StatusCodes.Status500InternalServerError)
                _logger.LogError(ex, "İdarə olunmayan xəta. Path: {Path}", context.Request.Path);
            else
                _logger.LogWarning("Biznes xətası: {Message}. Path: {Path}",
                    ex.Message, context.Request.Path);

            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";

            // 500 halında exception mətni istifadəçiyə göndərilmir —
            // stack trace-də baza strukturu, fayl yolları ola bilər.
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status,
                Title = message,
                Instance = context.Request.Path
            });
        }
    }
}
