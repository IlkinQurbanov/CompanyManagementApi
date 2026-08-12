using AutoMapper;
using CompanyManagement.Application.DTOs;
using CompanyManagement.Domain.Entities;

namespace CompanyManagement.Application.Mapping;

public class EmployeeProfile : Profile
{
    public EmployeeProfile()
    {
        CreateMap<CreateEmployeeRequest, Employee>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Department, o => o.Ignore())
            .ForMember(d => d.UserId, o => o.Ignore())
            .ForMember(d => d.User, o => o.Ignore())
            .ForMember(d => d.Payments, o => o.Ignore())
            .ForMember(d => d.IsActive, o => o.MapFrom(_ => true));

        CreateMap<Employee, EmployeeDto>()
            .ForMember(d => d.FullName,
                       o => o.MapFrom(s => $"{s.FirstName} {s.LastName}"))
            .ForMember(d => d.DepartmentName,
                       o => o.MapFrom(s => s.Department != null ? s.Department.Name : string.Empty));

        // Qismən (partial) update: yalnız göndərilən sahələr köçürülür.
        //
        // Şərtlər hər sahə üçün ayrıca yazılıb, ForAllMembers ilə yox. Səbəb:
        // int?/decimal? mənbə sahəsi int/decimal təyinat sahəsinə köçürüləndə
        // ForAllMembers-in şərtinə artıq çevrilmiş dəyər (null əvəzinə 0) gəlir.
        // Nəticədə göndərilməyən Age sahəsi 0-a düşür və CK_Employee_Age pozulur.
        // Mənbənin özünə (HasValue) baxmaq bu tələni tamamilə aradan qaldırır.
        CreateMap<UpdateEmployeeRequest, Employee>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.IsActive, o => o.Ignore())
            .ForMember(d => d.Department, o => o.Ignore())
            .ForMember(d => d.UserId, o => o.Ignore())
            .ForMember(d => d.User, o => o.Ignore())
            .ForMember(d => d.Payments, o => o.Ignore())
            .ForMember(d => d.FirstName, o => o.Condition(s => s.FirstName != null))
            .ForMember(d => d.LastName, o => o.Condition(s => s.LastName != null))
            .ForMember(d => d.Email, o => o.Condition(s => s.Email != null))
            .ForMember(d => d.Address, o => o.Condition(s => s.Address != null))
            .ForMember(d => d.Note, o => o.Condition(s => s.Note != null))
            .ForMember(d => d.Age, o => o.Condition(s => s.Age.HasValue))
            .ForMember(d => d.Salary, o => o.Condition(s => s.Salary.HasValue))
            .ForMember(d => d.DepartmentId, o => o.Condition(s => s.DepartmentId.HasValue));
    }
}
