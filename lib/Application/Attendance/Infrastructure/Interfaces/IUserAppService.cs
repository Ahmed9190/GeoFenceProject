using System.Threading.Tasks;
using Application.Attendance.Infrastructure.DTOs;

namespace Application.Attendance.Infrastructure
{
    /// <summary>
    /// Application service for user management operations.
    /// </summary>
    public interface IUserAppService
    {
        Task<UserDto> GetAsync(Abp.Application.Services.Dto.EntityDto<long> input);
    }
}
