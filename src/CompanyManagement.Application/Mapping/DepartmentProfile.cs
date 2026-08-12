using AutoMapper;
using CompanyManagement.Application.DTOs;
using CompanyManagement.Domain.Entities;

namespace CompanyManagement.Application.Mapping;

public class DepartmentProfile : Profile
{
    public DepartmentProfile()
    {
        CreateMap<CreateDepartmentRequest, Department>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Employees, o => o.Ignore())
            .ForMember(d => d.IsActive, o => o.MapFrom(_ => true))
            .ForMember(d => d.CreatedAt, o => o.MapFrom(_ => DateTime.UtcNow));

        CreateMap<Department, DepartmentDto>()
            .ForMember(d => d.EmployeeCount, o => o.MapFrom(s => s.Employees.Count));

        CreateMap<UpdateDepartmentRequest, Department>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.IsActive, o => o.Ignore())
            .ForMember(d => d.CreatedAt, o => o.Ignore())
            .ForMember(d => d.Employees, o => o.Ignore())
            .ForAllMembers(o => o.Condition((_, _, value) => value != null));
    }
}
