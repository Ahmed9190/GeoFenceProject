using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Attendance.DTOs;
using Application.Attendance.Infrastructure;
using Application.Attendance.Infrastructure.DTOs;
using Application.Attendance.Models;
using Application.Attendance.Services;
using Application.Attendance.Services.Interfaces;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace Application.Tests.Attendance.Services
{
    public class AttendanceServiceTests
    {
        private readonly IAttendanceRepository _attendanceRepository;
        private readonly IGeoFenceService _geoFenceService;
        private readonly IShiftEmployeeAppService _shiftEmployeeAppService;
        private readonly IShiftLocationAppService _shiftLocationAppService;
        private readonly IUserAppService _userAppService;
        private readonly AttendanceService _sut;

        public AttendanceServiceTests()
        {
            _attendanceRepository = Substitute.For<IAttendanceRepository>();
            _geoFenceService = Substitute.For<IGeoFenceService>();
            _shiftEmployeeAppService = Substitute.For<IShiftEmployeeAppService>();
            _shiftLocationAppService = Substitute.For<IShiftLocationAppService>();
            _userAppService = Substitute.For<IUserAppService>();

            _sut = new AttendanceService(
                _attendanceRepository,
                _geoFenceService,
                _shiftEmployeeAppService,
                _shiftLocationAppService,
                _userAppService);
        }

        #region Test Data Setup

        private void SetupValidUser(long userId, long employeeId)
        {
            _userAppService.GetAsync(Arg.Any<Abp.Application.Services.Dto.EntityDto<long>>())
                .Returns(Task.FromResult(new UserDto { Id = userId, EmployeeId = employeeId }));
        }

        private void SetupValidShift(long employeeId, long shiftId)
        {
            _shiftEmployeeAppService.GetAllAsync(Arg.Any<Abp.Application.Services.Dto.PagedResultRequestDto>())
                .Returns(Task.FromResult(new PagedResultDto<ShiftEmployeeDto>
                {
                    Items = new List<ShiftEmployeeDto>
                    {
                        new() { Id = shiftId, EmployeeId = employeeId }
                    },
                    TotalCount = 1
                }));

            _shiftLocationAppService.GetAllAsync()
                .Returns(Task.FromResult(new List<ShiftLocationDto>
                {
                    new() { ShiftId = shiftId, Latitude = 30.0m, Longitude = 31.0m },
                    new() { ShiftId = shiftId, Latitude = 30.0m, Longitude = 31.5m },
                    new() { ShiftId = shiftId, Latitude = 30.5m, Longitude = 31.5m },
                    new() { ShiftId = shiftId, Latitude = 30.5m, Longitude = 31.0m }
                }));
        }

        private void SetupInsideZoneResponse()
        {
            _geoFenceService.ValidateLocationInPolygon(
                Arg.Any<LocationStatusRequestDto>(),
                Arg.Any<IReadOnlyList<GeoCoordinate>>())
                .Returns(new LocationStatusResponseDto
                {
                    Status = LocationStatus.InsideZone,
                    Inside = true,
                    Message = "Location confirmed inside the designated zone."
                });
        }

        private void SetupOutsideZoneResponse()
        {
            _geoFenceService.ValidateLocationInPolygon(
                Arg.Any<LocationStatusRequestDto>(),
                Arg.Any<IReadOnlyList<GeoCoordinate>>())
                .Returns(new LocationStatusResponseDto
                {
                    Status = LocationStatus.OutsideZone,
                    Inside = false,
                    Message = "Location is outside the designated zone."
                });
        }

        private static CheckInRequestDto CreateCheckInRequest()
        {
            return new CheckInRequestDto
            {
                Type = "checkIn",
                Timestamp = DateTime.UtcNow,
                Location = new AttendanceLocationDto
                {
                    Latitude = 30.0444,
                    Longitude = 31.2357,
                    Accuracy = 15.5,
                    FormattedAddress = "123 Main St, Cairo, Egypt"
                },
                DeviceInfo = "Samsung Galaxy S21, Android 13",
                Notes = "Arrived on time"
            };
        }

        private static CheckOutRequestDto CreateCheckOutRequest()
        {
            return new CheckOutRequestDto
            {
                Type = "checkOut",
                Timestamp = DateTime.UtcNow,
                Location = new AttendanceLocationDto
                {
                    Latitude = 30.0444,
                    Longitude = 31.2357,
                    Accuracy = 15.5,
                    FormattedAddress = "123 Main St, Cairo, Egypt"
                },
                DeviceInfo = "Samsung Galaxy S21, Android 13",
                Notes = "Leaving for the day"
            };
        }

        #endregion

        #region CheckIn Tests

        [Fact]
        public async Task CheckInAsync_ValidLocationAndNoOpenCheckIn_CreatesCheckInRecord()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);
            SetupValidShift(employeeId, 1);
            SetupInsideZoneResponse();

            _attendanceRepository.GetOpenCheckInAsync(employeeId)
                .Returns(Task.FromResult<AttendanceRecordDto?>(null));

            _attendanceRepository.CreateAsync(Arg.Any<AttendanceRecordDto>(), employeeId)
                .Returns(callInfo =>
                {
                    var record = callInfo.Arg<AttendanceRecordDto>();
                    return Task.FromResult(record);
                });

            var request = CreateCheckInRequest();

            // Act
            var result = await _sut.CheckInAsync(request, userId);

            // Assert
            result.Should().NotBeNull();
            result.Type.Should().Be("checkIn");
            result.DeviceInfo.Should().Be(request.DeviceInfo);
            result.Notes.Should().Be(request.Notes);
            result.Id.Should().StartWith("att_");
        }

        [Fact]
        public async Task CheckInAsync_AlreadyCheckedIn_ThrowsException()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);
            SetupValidShift(employeeId, 1);
            SetupInsideZoneResponse();

            _attendanceRepository.GetOpenCheckInAsync(employeeId)
                .Returns(Task.FromResult<AttendanceRecordDto?>(new AttendanceRecordDto
                {
                    Id = "att_existing",
                    Type = "checkIn",
                    Timestamp = DateTime.UtcNow.AddHours(-2)
                }));

            var request = CreateCheckInRequest();

            // Act & Assert
            await Assert.ThrowsAsync<Abp.UI.UserFriendlyException>(
                () => _sut.CheckInAsync(request, userId));
        }

        [Fact]
        public async Task CheckInAsync_OutsideZone_ThrowsException()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);
            SetupValidShift(employeeId, 1);
            SetupOutsideZoneResponse();

            var request = CreateCheckInRequest();

            // Act & Assert
            await Assert.ThrowsAsync<Abp.UI.UserFriendlyException>(
                () => _sut.CheckInAsync(request, userId));
        }

        [Fact]
        public async Task CheckInAsync_NoEmployeeAssigned_ThrowsException()
        {
            // Arrange
            const long userId = 1;
            _userAppService.GetAsync(Arg.Any<Abp.Application.Services.Dto.EntityDto<long>>())
                .Returns(Task.FromResult(new UserDto { Id = userId, EmployeeId = null }));

            var request = CreateCheckInRequest();

            // Act & Assert
            await Assert.ThrowsAsync<Abp.UI.UserFriendlyException>(
                () => _sut.CheckInAsync(request, userId));
        }

        #endregion

        #region CheckOut Tests

        [Fact]
        public async Task CheckOutAsync_ValidLocationWithOpenCheckIn_CreatesCheckOutRecord()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);
            SetupValidShift(employeeId, 1);
            SetupInsideZoneResponse();

            var checkInTime = DateTime.UtcNow.AddHours(-8);
            _attendanceRepository.GetOpenCheckInAsync(employeeId)
                .Returns(Task.FromResult<AttendanceRecordDto?>(new AttendanceRecordDto
                {
                    Id = "att_checkin",
                    Type = "checkIn",
                    Timestamp = checkInTime
                }));

            _attendanceRepository.CreateAsync(Arg.Any<AttendanceRecordDto>(), employeeId)
                .Returns(callInfo =>
                {
                    var record = callInfo.Arg<AttendanceRecordDto>();
                    return Task.FromResult(record);
                });

            var request = CreateCheckOutRequest();

            // Act
            var result = await _sut.CheckOutAsync(request, userId);

            // Assert
            result.Should().NotBeNull();
            result.Type.Should().Be("checkOut");
            result.PairCheckInId.Should().Be("att_checkin");
            result.Duration.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task CheckOutAsync_NoOpenCheckIn_ThrowsException()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);
            SetupValidShift(employeeId, 1);
            SetupInsideZoneResponse();

            _attendanceRepository.GetOpenCheckInAsync(employeeId)
                .Returns(Task.FromResult<AttendanceRecordDto?>(null));

            var request = CreateCheckOutRequest();

            // Act & Assert
            await Assert.ThrowsAsync<Abp.UI.UserFriendlyException>(
                () => _sut.CheckOutAsync(request, userId));
        }

        [Fact]
        public async Task CheckOutAsync_OutsideZone_ThrowsException()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);
            SetupValidShift(employeeId, 1);
            SetupOutsideZoneResponse();

            var request = CreateCheckOutRequest();

            // Act & Assert
            await Assert.ThrowsAsync<Abp.UI.UserFriendlyException>(
                () => _sut.CheckOutAsync(request, userId));
        }

        #endregion

        #region GetTodayAttendance Tests

        [Fact]
        public async Task GetTodayAttendanceAsync_HasRecord_ReturnsRecord()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);

            var expectedRecord = new AttendanceRecordDto
            {
                Id = "att_today",
                Type = "checkIn",
                Timestamp = DateTime.UtcNow.Date.AddHours(9)
            };

            _attendanceRepository.GetTodayAttendanceAsync(employeeId)
                .Returns(Task.FromResult<AttendanceRecordDto?>(expectedRecord));

            // Act
            var result = await _sut.GetTodayAttendanceAsync(userId);

            // Assert
            result.Should().NotBeNull();
            result!.Id.Should().Be("att_today");
        }

        [Fact]
        public async Task GetTodayAttendanceAsync_NoRecord_ReturnsNull()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);

            _attendanceRepository.GetTodayAttendanceAsync(employeeId)
                .Returns(Task.FromResult<AttendanceRecordDto?>(null));

            // Act
            var result = await _sut.GetTodayAttendanceAsync(userId);

            // Assert
            result.Should().BeNull();
        }

        #endregion

        #region GetHistory Tests

        [Fact]
        public async Task GetHistoryAsync_ValidRequest_ReturnsPaginatedResults()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);

            var items = new List<AttendanceRecordDto>
            {
                new() { Id = "att_1", Type = "checkIn", Timestamp = DateTime.UtcNow.AddDays(-1) },
                new() { Id = "att_2", Type = "checkOut", Timestamp = DateTime.UtcNow.AddDays(-1) }
            };

            _attendanceRepository.GetHistoryAsync(
                employeeId,
                Arg.Any<DateTime?>(),
                Arg.Any<DateTime?>(),
                Arg.Any<string?>(),
                Arg.Any<int>(),
                Arg.Any<int>())
                .Returns(Task.FromResult((items, 2)));

            var request = new GetHistoryRequestDto
            {
                StartDate = DateTime.UtcNow.AddDays(-30),
                EndDate = DateTime.UtcNow,
                SkipCount = 0,
                MaxResultCount = 10
            };

            // Act
            var result = await _sut.GetHistoryAsync(request, userId);

            // Assert
            result.Should().NotBeNull();
            result.TotalCount.Should().Be(2);
            result.Items.Should().HaveCount(2);
        }

        [Fact]
        public async Task GetHistoryAsync_WithKeywordFilter_PassesFilterToRepository()
        {
            // Arrange
            const long userId = 1;
            const long employeeId = 100;
            SetupValidUser(userId, employeeId);

            _attendanceRepository.GetHistoryAsync(
                employeeId,
                Arg.Any<DateTime?>(),
                Arg.Any<DateTime?>(),
                "checkIn",
                Arg.Any<int>(),
                Arg.Any<int>())
                .Returns(Task.FromResult((new List<AttendanceRecordDto>(), 0)));

            var request = new GetHistoryRequestDto
            {
                Keyword = "checkIn",
                SkipCount = 0,
                MaxResultCount = 10
            };

            // Act
            await _sut.GetHistoryAsync(request, userId);

            // Assert
            await _attendanceRepository.Received(1).GetHistoryAsync(
                employeeId,
                Arg.Any<DateTime?>(),
                Arg.Any<DateTime?>(),
                "checkIn",
                0,
                10);
        }

        #endregion
    }
}
