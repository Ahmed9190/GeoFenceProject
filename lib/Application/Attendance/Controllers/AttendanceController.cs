using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Application.Attendance.DTOs;
using Application.Attendance.Models;
using Application.Attendance.Services.Interfaces;
using Application.Attendance.Infrastructure;
using Abp.UI;

namespace Application.Attendance.Controllers
{
    /// <summary>
    /// API controller for attendance-related operations including check-in, check-out, and history.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _attendanceService;
        private readonly IGeoFenceService _geoFenceService;
        private readonly IAuthenticationService _authenticationService;
        private readonly IShiftEmployeeAppService _shiftEmployeeAppService;
        private readonly IShiftLocationAppService _shiftLocationAppService;
        private readonly IUserAppService _userAppService;
        private readonly IAbpSession _abpSession;

        public AttendanceController(
            IAttendanceService attendanceService,
            IGeoFenceService geoFenceService,
            IAuthenticationService authenticationService,
            IShiftEmployeeAppService shiftEmployeeAppService,
            IShiftLocationAppService shiftLocationAppService,
            IUserAppService userAppService,
            IAbpSession abpSession)
        {
            _attendanceService = attendanceService;
            _geoFenceService = geoFenceService;
            _authenticationService = authenticationService;
            _shiftEmployeeAppService = shiftEmployeeAppService;
            _shiftLocationAppService = shiftLocationAppService;
            _userAppService = userAppService;
            _abpSession = abpSession;
        }

        /// <summary>
        /// Records an employee check-in with location validation.
        /// </summary>
        /// <param name="request">The check-in request data including location, timestamp, and device info.</param>
        /// <returns>An API response containing the created attendance record.</returns>
        [HttpPost("CheckIn")]
        public async Task<AbpApiResponse<AttendanceRecordDto>> CheckIn([FromBody] CheckInRequestDto request)
        {
            await _authenticationService.ValidateUserAuthenticationAsync(HttpContext.User);

            var result = await _attendanceService.CheckInAsync(request, (long)_abpSession.UserId!);

            return AbpApiResponse<AttendanceRecordDto>.CreateSuccess(result);
        }

        /// <summary>
        /// Records an employee check-out with location validation.
        /// </summary>
        /// <param name="request">The check-out request data including location, timestamp, and device info.</param>
        /// <returns>An API response containing the created attendance record.</returns>
        [HttpPost("CheckOut")]
        public async Task<AbpApiResponse<AttendanceRecordDto>> CheckOut([FromBody] CheckOutRequestDto request)
        {
            await _authenticationService.ValidateUserAuthenticationAsync(HttpContext.User);

            var result = await _attendanceService.CheckOutAsync(request, (long)_abpSession.UserId!);

            return AbpApiResponse<AttendanceRecordDto>.CreateSuccess(result);
        }

        /// <summary>
        /// Gets today's attendance record for the current user.
        /// </summary>
        /// <returns>An API response containing today's attendance record.</returns>
        [HttpGet("GetTodayAttendance")]
        public async Task<AbpApiResponse<AttendanceRecordDto?>> GetTodayAttendance()
        {
            await _authenticationService.ValidateUserAuthenticationAsync(HttpContext.User);

            var result = await _attendanceService.GetTodayAttendanceAsync((long)_abpSession.UserId!);

            return AbpApiResponse<AttendanceRecordDto?>.CreateSuccess(result);
        }

        /// <summary>
        /// Gets attendance history with pagination and filtering.
        /// </summary>
        /// <param name="startDate">Optional start date filter.</param>
        /// <param name="endDate">Optional end date filter.</param>
        /// <param name="SkipCount">Number of records to skip for pagination.</param>
        /// <param name="MaxResultCount">Maximum number of records to return.</param>
        /// <param name="Keyword">Optional keyword filter (checkIn or checkOut).</param>
        /// <returns>An API response containing paginated attendance history.</returns>
        [HttpGet("GetHistory")]
        public async Task<AbpApiResponse<AttendanceHistoryResponseDto>> GetHistory(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int SkipCount = 0,
            [FromQuery] int MaxResultCount = 10,
            [FromQuery] string? Keyword = null)
        {
            await _authenticationService.ValidateUserAuthenticationAsync(HttpContext.User);

            var request = new GetHistoryRequestDto
            {
                StartDate = startDate,
                EndDate = endDate,
                SkipCount = SkipCount,
                MaxResultCount = MaxResultCount,
                Keyword = Keyword
            };

            var result = await _attendanceService.GetHistoryAsync(request, (long)_abpSession.UserId!);

            return AbpApiResponse<AttendanceHistoryResponseDto>.CreateSuccess(result);
        }

        /// <summary>
        /// Validates whether the current user's location is within their assigned shift zone.
        /// </summary>
        /// <param name="request">The location data including latitude, longitude, and GPS accuracy.</param>
        /// <returns>An API response containing the location validation result.</returns>
        [HttpPost("GetLocationStatus")]
        public async Task<AbpApiResponse<LocationStatusResponseDto>> GetLocationStatus(
            [FromBody] LocationStatusRequestDto request)
        {
            await _authenticationService.ValidateUserAuthenticationAsync(HttpContext.User);

            var user = await _userAppService.GetAsync(
                new Abp.Application.Services.Dto.EntityDto<long>((long)_abpSession.UserId!));

            if (user.EmployeeId == null)
                throw new UserFriendlyException("Employee must be assigned to user.");

            var polygonCoordinates = await GetEmployeeShiftPolygon(user.EmployeeId.Value);

            var result = _geoFenceService.ValidateLocationInPolygon(request, polygonCoordinates);

            return AbpApiResponse<LocationStatusResponseDto>.CreateSuccess(result);
        }

        private async Task<IReadOnlyList<GeoCoordinate>> GetEmployeeShiftPolygon(long employeeId)
        {
            var shiftEmployees = await _shiftEmployeeAppService.GetAllAsync(
                new Abp.Application.Services.Dto.PagedResultRequestDto
                {
                    MaxResultCount = int.MaxValue,
                    SkipCount = 0
                });

            var shiftEmployee = shiftEmployees.Items.FirstOrDefault(a => a.EmployeeId == employeeId);

            if (shiftEmployee == null)
                throw new UserFriendlyException("No shift assigned to employee.");

            var allShiftLocations = await _shiftLocationAppService.GetAllAsync();
            var employeeShiftLocations = allShiftLocations
                .Where(a => a.ShiftId == shiftEmployee.Id)
                .ToList();

            if (employeeShiftLocations.Count < 3)
                throw new UserFriendlyException("Shift zone must have at least 3 boundary points.");

            return employeeShiftLocations
                .Select(loc => new GeoCoordinate((double)loc.Latitude, (double)loc.Longitude))
                .ToList();
        }
    }
}
