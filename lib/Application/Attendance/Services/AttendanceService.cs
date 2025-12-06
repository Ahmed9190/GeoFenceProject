using System;
using System.Threading.Tasks;
using Application.Attendance.DTOs;
using Application.Attendance.Infrastructure;
using Application.Attendance.Models;
using Application.Attendance.Services.Interfaces;
using Abp.UI;

namespace Application.Attendance.Services
{
    /// <summary>
    /// Implementation of attendance management service.
    /// Handles business logic for check-in, check-out, and attendance history.
    /// </summary>
    public sealed class AttendanceService : IAttendanceService
    {
        private readonly IAttendanceRepository _attendanceRepository;
        private readonly IGeoFenceService _geoFenceService;
        private readonly IShiftEmployeeAppService _shiftEmployeeAppService;
        private readonly IShiftLocationAppService _shiftLocationAppService;
        private readonly IUserAppService _userAppService;

        public AttendanceService(
            IAttendanceRepository attendanceRepository,
            IGeoFenceService geoFenceService,
            IShiftEmployeeAppService shiftEmployeeAppService,
            IShiftLocationAppService shiftLocationAppService,
            IUserAppService userAppService)
        {
            _attendanceRepository = attendanceRepository;
            _geoFenceService = geoFenceService;
            _shiftEmployeeAppService = shiftEmployeeAppService;
            _shiftLocationAppService = shiftLocationAppService;
            _userAppService = userAppService;
        }

        public async Task<AttendanceRecordDto> CheckInAsync(CheckInRequestDto request, long userId)
        {
            var employee = await GetEmployeeAsync(userId);
            
            // Validate location is within geofence
            await ValidateLocationInGeofenceAsync(request.Location, employee.EmployeeId!.Value);

            // Check if there's already an open check-in
            var openCheckIn = await _attendanceRepository.GetOpenCheckInAsync(employee.EmployeeId.Value);
            if (openCheckIn != null)
            {
                throw new UserFriendlyException("You already have an active check-in. Please check out first.");
            }

            var record = new AttendanceRecordDto
            {
                Id = GenerateAttendanceId(),
                Type = "checkIn",
                Timestamp = request.Timestamp,
                Location = request.Location,
                DeviceInfo = request.DeviceInfo,
                Notes = request.Notes
            };

            return await _attendanceRepository.CreateAsync(record, employee.EmployeeId.Value);
        }

        public async Task<AttendanceRecordDto> CheckOutAsync(CheckOutRequestDto request, long userId)
        {
            var employee = await GetEmployeeAsync(userId);

            // Validate location is within geofence
            await ValidateLocationInGeofenceAsync(request.Location, employee.EmployeeId!.Value);

            // Verify there's an open check-in to pair with
            var openCheckIn = await _attendanceRepository.GetOpenCheckInAsync(employee.EmployeeId.Value);
            if (openCheckIn == null)
            {
                throw new UserFriendlyException("No active check-in found. Please check in first.");
            }

            // Calculate duration if not provided
            var duration = request.Duration;
            if (string.IsNullOrEmpty(duration))
            {
                var timeSpan = request.Timestamp - openCheckIn.Timestamp;
                duration = timeSpan.ToString(@"hh\:mm\:ss");
            }

            var record = new AttendanceRecordDto
            {
                Id = GenerateAttendanceId(),
                Type = "checkOut",
                Timestamp = request.Timestamp,
                Location = request.Location,
                DeviceInfo = request.DeviceInfo,
                Notes = request.Notes,
                PairCheckInId = openCheckIn.Id,
                Duration = duration
            };

            return await _attendanceRepository.CreateAsync(record, employee.EmployeeId.Value);
        }

        public async Task<AttendanceRecordDto?> GetTodayAttendanceAsync(long userId)
        {
            var employee = await GetEmployeeAsync(userId);
            return await _attendanceRepository.GetTodayAttendanceAsync(employee.EmployeeId!.Value);
        }

        public async Task<AttendanceHistoryResponseDto> GetHistoryAsync(GetHistoryRequestDto request, long userId)
        {
            var employee = await GetEmployeeAsync(userId);

            var (items, totalCount) = await _attendanceRepository.GetHistoryAsync(
                employee.EmployeeId!.Value,
                request.StartDate,
                request.EndDate,
                request.Keyword,
                request.SkipCount,
                request.MaxResultCount);

            return new AttendanceHistoryResponseDto
            {
                Items = items,
                TotalCount = totalCount
            };
        }

        private async Task<Infrastructure.DTOs.UserDto> GetEmployeeAsync(long userId)
        {
            var user = await _userAppService.GetAsync(
                new Abp.Application.Services.Dto.EntityDto<long>(userId));

            if (user.EmployeeId == null)
            {
                throw new UserFriendlyException("Employee must be assigned to user.");
            }

            return user;
        }

        private async Task ValidateLocationInGeofenceAsync(AttendanceLocationDto location, long employeeId)
        {
            var polygonCoordinates = await GetEmployeeShiftPolygonAsync(employeeId);

            var locationRequest = new LocationStatusRequestDto
            {
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                Accuracy = location.Accuracy
            };

            var result = _geoFenceService.ValidateLocationInPolygon(locationRequest, polygonCoordinates);

            if (result.Status == LocationStatus.OutsideZone)
            {
                throw new UserFriendlyException("You are outside the designated work zone. Please move to your assigned area.");
            }

            if (result.Status == LocationStatus.InvalidLocation)
            {
                throw new UserFriendlyException("Invalid location coordinates provided.");
            }

            // Note: LocationStatus.Uncertain is allowed - the system will accept
            // attendance when the user is near the boundary within GPS accuracy
        }

        private async Task<System.Collections.Generic.IReadOnlyList<GeoCoordinate>> GetEmployeeShiftPolygonAsync(long employeeId)
        {
            var shiftEmployees = await _shiftEmployeeAppService.GetAllAsync(
                new Abp.Application.Services.Dto.PagedResultRequestDto
                {
                    MaxResultCount = int.MaxValue,
                    SkipCount = 0
                });

            var shiftEmployee = shiftEmployees.Items.Find(a => a.EmployeeId == employeeId);

            if (shiftEmployee == null)
            {
                throw new UserFriendlyException("No shift assigned to employee.");
            }

            var allShiftLocations = await _shiftLocationAppService.GetAllAsync();
            var employeeShiftLocations = allShiftLocations
                .Where(a => a.ShiftId == shiftEmployee.Id)
                .ToList();

            if (employeeShiftLocations.Count < 3)
            {
                throw new UserFriendlyException("Shift zone must have at least 3 boundary points.");
            }

            return employeeShiftLocations
                .Select(loc => new GeoCoordinate((double)loc.Latitude, (double)loc.Longitude))
                .ToList();
        }

        private static string GenerateAttendanceId()
        {
            return $"att_{Guid.NewGuid():N}";
        }
    }
}
