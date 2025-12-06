using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Application.Attendance.DTOs;

namespace Application.Attendance.Services.Interfaces
{
    /// <summary>
    /// Provides attendance management services including check-in, check-out, and history retrieval.
    /// </summary>
    public interface IAttendanceService
    {
        /// <summary>
        /// Records an employee check-in.
        /// </summary>
        /// <param name="request">The check-in request data.</param>
        /// <param name="userId">The authenticated user's ID.</param>
        /// <returns>The created attendance record.</returns>
        Task<AttendanceRecordDto> CheckInAsync(CheckInRequestDto request, long userId);

        /// <summary>
        /// Records an employee check-out.
        /// </summary>
        /// <param name="request">The check-out request data.</param>
        /// <param name="userId">The authenticated user's ID.</param>
        /// <returns>The created attendance record.</returns>
        Task<AttendanceRecordDto> CheckOutAsync(CheckOutRequestDto request, long userId);

        /// <summary>
        /// Gets today's attendance record for the specified user.
        /// </summary>
        /// <param name="userId">The authenticated user's ID.</param>
        /// <returns>Today's attendance record, or null if none exists.</returns>
        Task<AttendanceRecordDto?> GetTodayAttendanceAsync(long userId);

        /// <summary>
        /// Gets attendance history for the specified user with pagination and filtering.
        /// </summary>
        /// <param name="request">The history request with filters and pagination.</param>
        /// <param name="userId">The authenticated user's ID.</param>
        /// <returns>Paginated attendance history.</returns>
        Task<AttendanceHistoryResponseDto> GetHistoryAsync(GetHistoryRequestDto request, long userId);
    }
}
