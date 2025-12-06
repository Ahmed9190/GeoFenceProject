using System;
using System.Text.Json.Serialization;

namespace Application.Attendance.DTOs
{
    /// <summary>
    /// Represents location data for attendance operations.
    /// </summary>
    public class AttendanceLocationDto
    {
        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }

        [JsonPropertyName("accuracy")]
        public double Accuracy { get; set; }

        [JsonPropertyName("formatted_address")]
        public string? FormattedAddress { get; set; }
    }

    /// <summary>
    /// Request DTO for CheckIn operation.
    /// </summary>
    public class CheckInRequestDto
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "checkIn";

        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        [JsonPropertyName("location")]
        public AttendanceLocationDto Location { get; set; } = new();

        [JsonPropertyName("device_info")]
        public string? DeviceInfo { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Request DTO for CheckOut operation.
    /// </summary>
    public class CheckOutRequestDto
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "checkOut";

        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        [JsonPropertyName("location")]
        public AttendanceLocationDto Location { get; set; } = new();

        [JsonPropertyName("device_info")]
        public string? DeviceInfo { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }

        [JsonPropertyName("pair_check_in_id")]
        public string? PairCheckInId { get; set; }

        [JsonPropertyName("duration")]
        public string? Duration { get; set; }
    }

    /// <summary>
    /// Response DTO for attendance records.
    /// </summary>
    public class AttendanceRecordDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        [JsonPropertyName("location")]
        public AttendanceLocationDto Location { get; set; } = new();

        [JsonPropertyName("device_info")]
        public string? DeviceInfo { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }

        [JsonPropertyName("pair_check_in_id")]
        public string? PairCheckInId { get; set; }

        [JsonPropertyName("duration")]
        public string? Duration { get; set; }
    }

    /// <summary>
    /// Request DTO for GetHistory operation.
    /// </summary>
    public class GetHistoryRequestDto
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int SkipCount { get; set; } = 0;
        public int MaxResultCount { get; set; } = 10;
        public string? Keyword { get; set; }
    }

    /// <summary>
    /// Response DTO for paginated history results.
    /// </summary>
    public class AttendanceHistoryResponseDto
    {
        [JsonPropertyName("totalCount")]
        public int TotalCount { get; set; }

        [JsonPropertyName("items")]
        public List<AttendanceRecordDto> Items { get; set; } = new();
    }
}
