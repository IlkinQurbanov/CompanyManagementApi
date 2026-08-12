using AutoMapper;
using CompanyManagement.Application.DTOs;
using CompanyManagement.Domain.Entities;

namespace CompanyManagement.Application.Mapping;

public class PayrollProfile : Profile
{
    public PayrollProfile()
    {
        CreateMap<PayrollRun, PayrollRunDto>();

        CreateMap<SalaryPayment, SalaryPaymentDto>()
            .ForMember(d => d.EmployeeFullName,
                       o => o.MapFrom(s => s.Employee != null
                           ? $"{s.Employee.FirstName} {s.Employee.LastName}"
                           : string.Empty));
    }
}
