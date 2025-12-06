using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Attendance.DTOs;

namespace Application.Attendance.Infrastructure
{
    /// <summary>
    /// Repository for attendance data access operations.
    /// </summary>
    public interface IAttendanceRepository
    {
        /// <summary>
        /// Creates a new attendance record.
        /// </summary>
        Task<AttendanceRecordDto> CreateAsync(AttendanceRecordDto record, long employeeId);

        /// <summary>
        /// Gets today's attendance record for an employee.
        /// </summary>
        Task<AttendanceRecordDto?> GetTodayAttendanceAsync(long employeeId);

        /// <summary>
        /// Gets the latest check-in record that hasn't been checked out.
        /// </summary>
        Task<AttendanceRecordDto?> GetOpenCheckInAsync(long employeeId);

        /// <summary>
        /// Gets attendance history with filtering and pagination.
        /// </summary>
        Task<(List<AttendanceRecordDto> Items, int TotalCount)> GetHistoryAsync(
            long employeeId,
            DateTime? startDate,
            DateTime? endDate,
            string? keyword,
            int skipCount,
            int maxResultCount);

        /// <summary>
        /// Updates an existing attendance record.
        /// </summary>
        Task<AttendanceRecordDto> UpdateAsync(AttendanceRecordDto record);
    }
}
