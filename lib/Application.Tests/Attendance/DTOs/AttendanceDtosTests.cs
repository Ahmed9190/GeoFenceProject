using System;
using System.Text.Json;
using Application.Attendance.DTOs;
using FluentAssertions;
using Xunit;

namespace Application.Tests.Attendance.DTOs
{
    public class AttendanceDtosTests
    {
        #region CheckInRequestDto Tests

        [Fact]
        public void CheckInRequestDto_Serialization_CorrectJsonPropertyNames()
        {
            // Arrange
            var dto = new CheckInRequestDto
            {
                Type = "checkIn",
                Timestamp = new DateTime(2023, 12, 5, 9, 0, 0, DateTimeKind.Utc),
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

            // Act
            var json = JsonSerializer.Serialize(dto);

            // Assert
            json.Should().Contain("\"type\":");
            json.Should().Contain("\"timestamp\":");
            json.Should().Contain("\"location\":");
            json.Should().Contain("\"device_info\":");
            json.Should().Contain("\"notes\":");
            json.Should().Contain("\"latitude\":");
            json.Should().Contain("\"longitude\":");
            json.Should().Contain("\"accuracy\":");
            json.Should().Contain("\"formatted_address\":");
        }

        [Fact]
        public void CheckInRequestDto_Deserialization_FromApiFormat()
        {
            // Arrange
            var json = @"{
                ""type"": ""checkIn"",
                ""timestamp"": ""2023-12-05T09:00:00.000Z"",
                ""location"": {
                    ""latitude"": 30.0444,
                    ""longitude"": 31.2357,
                    ""accuracy"": 15.5,
                    ""formatted_address"": ""123 Main St, Cairo, Egypt""
                },
                ""device_info"": ""Samsung Galaxy S21, Android 13"",
                ""notes"": ""Arrived on time""
            }";

            // Act
            var dto = JsonSerializer.Deserialize<CheckInRequestDto>(json);

            // Assert
            dto.Should().NotBeNull();
            dto!.Type.Should().Be("checkIn");
            dto.Location.Latitude.Should().Be(30.0444);
            dto.Location.Longitude.Should().Be(31.2357);
            dto.Location.Accuracy.Should().Be(15.5);
            dto.Location.FormattedAddress.Should().Be("123 Main St, Cairo, Egypt");
            dto.DeviceInfo.Should().Be("Samsung Galaxy S21, Android 13");
            dto.Notes.Should().Be("Arrived on time");
        }

        #endregion

        #region CheckOutRequestDto Tests

        [Fact]
        public void CheckOutRequestDto_Serialization_IncludesAllFields()
        {
            // Arrange
            var dto = new CheckOutRequestDto
            {
                Type = "checkOut",
                Timestamp = new DateTime(2023, 12, 5, 17, 0, 0, DateTimeKind.Utc),
                Location = new AttendanceLocationDto
                {
                    Latitude = 30.0444,
                    Longitude = 31.2357,
                    Accuracy = 15.5
                },
                DeviceInfo = "Samsung Galaxy S21, Android 13",
                Notes = "Leaving for the day",
                PairCheckInId = "2023-12-05T09:00:00.000Z",
                Duration = "08:00:00"
            };

            // Act
            var json = JsonSerializer.Serialize(dto);

            // Assert
            json.Should().Contain("\"pair_check_in_id\":");
            json.Should().Contain("\"duration\":");
        }

        [Fact]
        public void CheckOutRequestDto_Deserialization_FromApiFormat()
        {
            // Arrange
            var json = @"{
                ""type"": ""checkOut"",
                ""timestamp"": ""2023-12-05T17:00:00.000Z"",
                ""location"": {
                    ""latitude"": 30.0444,
                    ""longitude"": 31.2357,
                    ""accuracy"": 15.5
                },
                ""device_info"": ""Samsung Galaxy S21, Android 13"",
                ""notes"": ""Leaving for the day"",
                ""pair_check_in_id"": ""2023-12-05T09:00:00.000Z"",
                ""duration"": ""08:00:00""
            }";

            // Act
            var dto = JsonSerializer.Deserialize<CheckOutRequestDto>(json);

            // Assert
            dto.Should().NotBeNull();
            dto!.Type.Should().Be("checkOut");
            dto.PairCheckInId.Should().Be("2023-12-05T09:00:00.000Z");
            dto.Duration.Should().Be("08:00:00");
        }

        #endregion

        #region AttendanceRecordDto Tests

        [Fact]
        public void AttendanceRecordDto_Serialization_MatchesExpectedFormat()
        {
            // Arrange
            var dto = new AttendanceRecordDto
            {
                Id = "att_1",
                Type = "checkIn",
                Timestamp = new DateTime(2023, 12, 5, 9, 0, 0, DateTimeKind.Utc),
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

            // Act
            var json = JsonSerializer.Serialize(dto);

            // Assert
            json.Should().Contain("\"id\":\"att_1\"");
            json.Should().Contain("\"type\":\"checkIn\"");
        }

        #endregion

        #region AbpApiResponse Tests

        [Fact]
        public void AbpApiResponse_CreateSuccess_SetsCorrectFields()
        {
            // Arrange
            var result = new AttendanceRecordDto { Id = "att_1", Type = "checkIn" };

            // Act
            var response = AbpApiResponse<AttendanceRecordDto>.CreateSuccess(result);

            // Assert
            response.Success.Should().BeTrue();
            response.UnAuthorizedRequest.Should().BeFalse();
            response.Abp.Should().BeTrue();
            response.Result.Should().NotBeNull();
            response.Result!.Id.Should().Be("att_1");
            response.Error.Should().BeNull();
        }

        [Fact]
        public void AbpApiResponse_CreateError_SetsCorrectFields()
        {
            // Act
            var response = AbpApiResponse<AttendanceRecordDto>.CreateError("Something went wrong", 500);

            // Assert
            response.Success.Should().BeFalse();
            response.Error.Should().NotBeNull();
            response.Error!.Message.Should().Be("Something went wrong");
            response.Error.Code.Should().Be(500);
        }

        [Fact]
        public void AbpApiResponse_CreateUnauthorized_SetsCorrectFields()
        {
            // Act
            var response = AbpApiResponse<AttendanceRecordDto>.CreateUnauthorized("Please login");

            // Assert
            response.Success.Should().BeFalse();
            response.UnAuthorizedRequest.Should().BeTrue();
            response.Error.Should().NotBeNull();
            response.Error!.Code.Should().Be(401);
        }

        [Fact]
        public void AbpApiResponse_Serialization_MatchesExpectedFormat()
        {
            // Arrange
            var record = new AttendanceRecordDto
            {
                Id = "att_1",
                Type = "checkIn",
                Timestamp = new DateTime(2023, 12, 5, 9, 0, 0, DateTimeKind.Utc),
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
            var response = AbpApiResponse<AttendanceRecordDto>.CreateSuccess(record);

            // Act
            var json = JsonSerializer.Serialize(response);

            // Assert
            json.Should().Contain("\"result\":");
            json.Should().Contain("\"targetUrl\":");
            json.Should().Contain("\"success\":true");
            json.Should().Contain("\"error\":");
            json.Should().Contain("\"unAuthorizedRequest\":false");
            json.Should().Contain("\"__abp\":true");
        }

        #endregion

        #region GetHistoryRequestDto Tests

        [Fact]
        public void GetHistoryRequestDto_DefaultValues_AreCorrect()
        {
            // Act
            var dto = new GetHistoryRequestDto();

            // Assert
            dto.SkipCount.Should().Be(0);
            dto.MaxResultCount.Should().Be(10);
            dto.StartDate.Should().BeNull();
            dto.EndDate.Should().BeNull();
            dto.Keyword.Should().BeNull();
        }

        #endregion
    }
}
