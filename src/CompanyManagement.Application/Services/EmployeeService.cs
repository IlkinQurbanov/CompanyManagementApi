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

public class EmployeeService : IEmployeeService
{
    private readonly IAppDbContext _db;
    private readonly IMapper _mapper;
    private readonly ICurrentUser _currentUser;
    private readonly IAuthorizationService _authorization;
    private readonly ILogger<EmployeeService> _logger;

    public EmployeeService(
        IAppDbContext db,
        IMapper mapper,
        ICurrentUser currentUser,
        IAuthorizationService authorization,
        ILogger<EmployeeService> logger)
    {
        _db = db;
        _mapper = mapper;
        _currentUser = currentUser;
        _authorization = authorization;
        _logger = logger;
    }

    public async Task<PagedResult<EmployeeDto>> GetPagedAsync(
        EmployeeQueryParameters p, CancellationToken ct)
    {
        var query = _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .AsQueryable();

        // Siyahıda "icazə var / yox" yoxlaması kifayət etmir — sorğunun özü məhdudlaşdırılır.
        query = ApplyScope(query);

        if (p.DepartmentId.HasValue)
            query = query.Where(e => e.DepartmentId == p.DepartmentId.Value);

        if (p.IsActive.HasValue)
            query = query.Where(e => e.IsActive == p.IsActive.Value);

        if (!string.IsNullOrWhiteSpace(p.Search))
        {
            var term = p.Search.Trim();
            query = query.Where(e =>
                e.FirstName.Contains(term) ||
                e.LastName.Contains(term) ||
                e.Email.Contains(term));
        }

        var total = await query.CountAsync(ct);

        var page = p.Page < 1 ? 1 : p.Page;

        var items = await query
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .Skip((page - 1) * p.PageSize)
            .Take(p.PageSize)
            .ToListAsync(ct);

        return new PagedResult<EmployeeDto>(
            _mapper.Map<List<EmployeeDto>>(items), total, page, p.PageSize);
    }

    public async Task<EmployeeDto> GetByIdAsync(int id, CancellationToken ct)
    {
        var employee = await _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("İşçi tapılmadı.");

        if (_currentUser.Role == UserRole.Employee)
        {
            if (employee.UserId != _currentUser.UserId)
                throw new ForbiddenException("Yalnız öz məlumatınıza baxa bilərsiniz.");
        }
        else
        {
            await EnsureSameDepartmentAsync(employee.DepartmentId);
        }

        return _mapper.Map<EmployeeDto>(employee);
    }

    public async Task<EmployeeDto> GetMeAsync(CancellationToken ct)
    {
        var employee = await _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.UserId == _currentUser.UserId, ct)
            ?? throw new NotFoundException("Hesabınıza bağlı işçi qeydi tapılmadı.");

        return _mapper.Map<EmployeeDto>(employee);
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeRequest req, CancellationToken ct)
    {
        // Rəhbər başqa departamentə işçi əlavə edə bilməz.
        await EnsureSameDepartmentAsync(req.DepartmentId);

        var department = await _db.Departments
            .FirstOrDefaultAsync(d => d.Id == req.DepartmentId, ct)
            ?? throw new NotFoundException("Departament tapılmadı.");

        if (!department.IsActive)
            throw new ValidationException("Deaktiv departamentə işçi əlavə etmək olmaz.");

        // Validator-dan sonra ikinci yoxlama — yarış vəziyyətinə (race condition) qarşı.
        if (await _db.Employees.AnyAsync(e => e.Email == req.Email, ct))
            throw new ConflictException("Bu email artıq qeydiyyatdan keçib.");

        var employee = _mapper.Map<Employee>(req);

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Yeni işçi əlavə olundu. EmployeeId: {Id}, By: {UserId}",
            employee.Id, _currentUser.UserId);

        employee.Department = department;
        return _mapper.Map<EmployeeDto>(employee);
    }

    public async Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeRequest req, CancellationToken ct)
    {
        var employee = await _db.Employees
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("İşçi tapılmadı.");

        if (req.Email is not null &&
            !string.Equals(req.Email, employee.Email, StringComparison.OrdinalIgnoreCase) &&
            await _db.Employees.AnyAsync(e => e.Email == req.Email && e.Id != id, ct))
        {
            throw new ConflictException("Bu email artıq qeydiyyatdan keçib.");
        }

        if (req.DepartmentId is not null && req.DepartmentId != employee.DepartmentId)
        {
            if (!await _db.Departments.AnyAsync(d => d.Id == req.DepartmentId && d.IsActive, ct))
                throw new NotFoundException("Departament tapılmadı və ya deaktivdir.");
        }

        _mapper.Map(req, employee);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("İşçi məlumatı yeniləndi. EmployeeId: {Id}, By: {UserId}",
            employee.Id, _currentUser.UserId);

        return _mapper.Map<EmployeeDto>(employee);
    }

    public async Task<EmployeeDto> ChangeStatusAsync(int id, bool isActive, CancellationToken ct)
    {
        var employee = await _db.Employees
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("İşçi tapılmadı.");

        await EnsureSameDepartmentAsync(employee.DepartmentId);

        if (employee.IsActive == isActive)
            return _mapper.Map<EmployeeDto>(employee);

        employee.IsActive = isActive;

        // İşçi deaktiv olanda login hesabı da bağlanır.
        if (employee.UserId is not null)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == employee.UserId, ct);
            if (user is not null && user.Role == UserRole.Employee)
                user.IsActive = isActive;
        }

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("İşçi statusu dəyişdi. EmployeeId: {Id}, IsActive: {Status}, By: {UserId}",
            employee.Id, isActive, _currentUser.UserId);

        return _mapper.Map<EmployeeDto>(employee);
    }

    private IQueryable<Employee> ApplyScope(IQueryable<Employee> query)
    {
        if (_currentUser.Role == UserRole.DepartmentManager)
            return query.Where(e => e.DepartmentId == _currentUser.DepartmentId);

        if (_currentUser.Role == UserRole.Employee)
            return query.Where(e => e.UserId == _currentUser.UserId);

        return query;   // Admin
    }

    private async Task EnsureSameDepartmentAsync(int departmentId)
    {
        var result = await _authorization.AuthorizeAsync(
            _currentUser.Principal, departmentId, Policies.SameDepartment);

        if (!result.Succeeded)
            throw new ForbiddenException("Bu departament üzrə əməliyyat aparmaq hüququnuz yoxdur.");
    }
}
