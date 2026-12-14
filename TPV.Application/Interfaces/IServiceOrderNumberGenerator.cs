using System;
using System.Threading.Tasks;

namespace TPV.Application.Interfaces;

public interface IServiceOrderNumberGenerator
{
    Task<string> AllocateAsync(int tenantId, int branchId, DateTime intakeDateTime);
}
