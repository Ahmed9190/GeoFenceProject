using System.Threading.Tasks;
using Application.Attendance.Infrastructure.DTOs;

namespace Application.Attendance.Infrastructure
{
    /// <summary>
    /// Application service for managing shift employee associations.
    /// </summary>
    public interface IShiftEmployeeAppService
    {
        Task<PagedResultDto<ShiftEmployeeDto>> GetAllAsync(Abp.Application.Services.Dto.PagedResultRequestDto input);
    }
}
