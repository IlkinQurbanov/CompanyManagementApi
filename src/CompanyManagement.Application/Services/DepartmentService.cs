using AutoMapper;
using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.Common;
using CompanyManagement.Application.DTOs;
using CompanyManagement.Domain.Entities;
using CompanyManagement.Domain.Enums;
using CompanyManagement.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CompanyManagement.Application.Services;

public class DepartmentService : IDepartmentService
{
    private readonly IAppDbContext _db;
    private readonly IMapper _mapper;
    private readonly ICurrentUser _currentUser;
    private readonly IAuthorizationService _authorization;
    private readonly ILogger<DepartmentService> _logger;

    public DepartmentService(
        IAppDbContext db,
        IMapper mapper,
        ICurrentUser currentUser,
        IAuthorizationService authorization,
        ILogger<DepartmentService> logger)
    {
        _db = db;
        _mapper = mapper;
        _currentUser = currentUser;
        _authorization = authorization;
        _logger = logger;
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetAllAsync(CancellationToken ct)
    {
        var query = _db.Departments.AsNoTracking().AsQueryable();

        // Rəhbər yalnız öz departamentini görür.
        if (_currentUser.Role == UserRole.DepartmentManager)
            query = query.Where(d => d.Id == _currentUser.DepartmentId);

        // EmployeeCount bazada hesablanır, bütün işçiləri yükləməyə ehtiyac yoxdur.
        return await query
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive,
                CreatedAt = d.CreatedAt,
                EmployeeCount = d.Employees.Count(e => e.IsActive)
            })
            .ToListAsync(ct);
    }

    public async Task<DepartmentDto> GetByIdAsync(int id, CancellationToken ct)
    {
        await EnsureSameDepartmentAsync(id);

        return await _db.Departments
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive,
                CreatedAt = d.CreatedAt,
                EmployeeCount = d.Employees.Count(e => e.IsActive)
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Departament tapılmadı.");
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetEmployeesAsync(int departmentId, CancellationToken ct)
    {
        await EnsureSameDepartmentAsync(departmentId);

        if (!await _db.Departments.AnyAsync(d => d.Id == departmentId, ct))
            throw new NotFoundException("Departament tapılmadı.");

        var employees = await _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.DepartmentId == departmentId)
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .ToListAsync(ct);

        return _mapper.Map<List<EmployeeDto>>(employees);
    }

    public async Task<DepartmentDto> CreateAsync(CreateDepartmentRequest req, CancellationToken ct)
    {
        if (await _db.Departments.AnyAsync(d => d.Name == req.Name, ct))
            throw new ConflictException("Bu adda departament artıq mövcuddur.");

        var department = _mapper.Map<Department>(req);

        _db.Departments.Add(department);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Departament yaradıldı. Id: {Id}, By: {UserId}",
            department.Id, _currentUser.UserId);

        return _mapper.Map<DepartmentDto>(department);
    }

    public async Task<DepartmentDto> UpdateAsync(int id, UpdateDepartmentRequest req, CancellationToken ct)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException("Departament tapılmadı.");

        if (req.Name is not null &&
            !string.Equals(req.Name, department.Name, StringComparison.OrdinalIgnoreCase) &&
            await _db.Departments.AnyAsync(d => d.Name == req.Name && d.Id != id, ct))
        {
            throw new ConflictException("Bu adda departament artıq mövcuddur.");
        }

        _mapper.Map(req, department);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Departament yeniləndi. Id: {Id}, By: {UserId}",
            department.Id, _currentUser.UserId);

        return _mapper.Map<DepartmentDto>(department);
    }

    /// <summary>Fiziki silmə yoxdur — tarixçə qorunur, departament yalnız deaktiv edilir.</summary>
    public async Task DeactivateAsync(int id, CancellationToken ct)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException("Departament tapılmadı.");

        if (await _db.Employees.AnyAsync(e => e.DepartmentId == id && e.IsActive, ct))
            throw new ConflictException(
                "Departamentdə aktiv işçilər var. Əvvəlcə onları başqa departamentə keçirin və ya deaktiv edin.");

        department.IsActive = false;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Departament deaktiv edildi. Id: {Id}, By: {UserId}",
            department.Id, _currentUser.UserId);
    }

    private async Task EnsureSameDepartmentAsync(int departmentId)
    {
        var result = await _authorization.AuthorizeAsync(
            _currentUser.Principal, departmentId, Policies.SameDepartment);

        if (!result.Succeeded)
            throw new ForbiddenException("Bu departament üzrə əməliyyat aparmaq hüququnuz yoxdur.");
    }
}
