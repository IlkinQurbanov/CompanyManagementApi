using System.Text;
using CompanyManagement.API.Filters;
using CompanyManagement.API.Middleware;
using CompanyManagement.Application.Common;
using CompanyManagement.Application.Validators;
using CompanyManagement.Infrastructure;
using CompanyManagement.Infrastructure.Persistence;
using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.Authorization;
using CompanyManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    // ---------- Konfiqurasiya ----------
    builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));

    var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
              ?? throw new InvalidOperationException("Jwt bölməsi tapılmadı.");

    if (string.IsNullOrWhiteSpace(jwt.Secret) || Encoding.UTF8.GetByteCount(jwt.Secret) < 32)
    {
        throw new InvalidOperationException(
            "Jwt:Secret təyin edilməyib və ya 32 baytdan qısadır. " +
            "dotnet user-secrets set \"Jwt:Secret\" \"<32+ simvol>\"");
    }

    // ---------- DI ----------
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddApplicationServices();

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            // "sub" claim-i avtomatik NameIdentifier-ə çevrilməsin.
            options.MapInboundClaims = false;

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwt.Issuer,
                ValidAudience = jwt.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
                RoleClaimType = System.Security.Claims.ClaimTypes.Role,
                NameClaimType = "sub",
                ClockSkew = TimeSpan.Zero      // defolt 5 dəqiqəlik güzəşt ləğv edilir
            };
        });

    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy(Policies.AdminOnly, policy =>
            policy.RequireRole(nameof(UserRole.Admin)));

        options.AddPolicy(Policies.ManagerOrAdmin, policy =>
            policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.DepartmentManager)));

        options.AddPolicy(Policies.SameDepartment, policy =>
            policy.AddRequirements(new SameDepartmentRequirement()));
    });

    builder.Services.AddScoped<IAuthorizationHandler, SameDepartmentHandler>();

    // Auto-validation sinxrondur, MustAsync qaydalarını icra edə bilmir - ValidationFilter işlədilir.
    builder.Services.AddValidatorsFromAssemblyContaining<CreateEmployeeRequestValidator>();

    // 400 cavabı tək yerdən - ValidationFilter-dən qaytarılır.
    builder.Services.Configure<ApiBehaviorOptions>(o => o.SuppressModelStateInvalidFilter = true);

    builder.Services.AddCors(options =>
        options.AddPolicy("Default", policy => policy
            .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                         ?? new[] { "http://localhost:3000" })
            .AllowAnyHeader()
            .AllowAnyMethod()));

    builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>());
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Şirkət Daxili İdarəetmə Modulu",
            Version = "v1",
            Description = "Departament, işçi və maaş ödənişi idarəetməsi"
        });

        var scheme = new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "JWT access token. Sadəcə token-i yapışdırın ('Bearer' yazmayın).",
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = JwtBearerDefaults.AuthenticationScheme
            }
        };

        options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, scheme);
        options.AddSecurityRequirement(new OpenApiSecurityRequirement { { scheme, Array.Empty<string>() } });

        options.SchemaFilter<RecordValidationSchemaFilter>();

        var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath)) options.IncludeXmlComments(xmlPath);
    });

    var app = builder.Build();

    // ---------- Pipeline ----------
    app.UseMiddleware<ExceptionHandlingMiddleware>();   // ən başda olmalıdır
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();
    app.UseCors("Default");

    app.UseAuthentication();
    app.UseMiddleware<PasswordExpirationMiddleware>();  // authentication-dan SONRA
    app.UseAuthorization();

    app.MapControllers();

    // ---------- Migrasiya + ilkin admin ----------
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        await DbSeeder.SeedAsync(db, hasher, app.Configuration, logger);
    }

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Tətbiq işə düşmədi.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Integration testlər üçün görünən olsun deyə
public partial class Program { }
