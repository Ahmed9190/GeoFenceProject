using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Attendance.Infrastructure.DTOs;

namespace Application.Attendance.Infrastructure
{
    /// <summary>
    /// Application service for managing shift location boundaries.
    /// </summary>
    public interface IShiftLocationAppService
    {
        Task<List<ShiftLocationDto>> GetAllAsync();
    }
}
