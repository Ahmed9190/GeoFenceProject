using System.Threading.Tasks;
using Application.Attendance.Infrastructure.DTOs;

namespace Application.Attendance.Infrastructure
{
    /// <summary>
    /// Repository for dashboard-related data access operations.
    /// </summary>
    public interface IDashboardRepository
    {
        Task<UserToken> GetUserToken(int userId);
    }
}
