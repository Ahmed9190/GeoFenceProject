using System.Text.Json.Serialization;

namespace Application.Attendance.DTOs
{
    public class LocationStatusRequestDto
    {
        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }

        [JsonPropertyName("accuracy")]
        public double Accuracy { get; set; }
    }

    public class LocationStatusResponseDto
    {
        [JsonPropertyName("inside")]
        public bool Inside { get; set; }

        [JsonPropertyName("status")]
        public LocationStatus Status { get; set; }

        [JsonPropertyName("distanceToBoundary")]
        public double DistanceToBoundaryMeters { get; set; }

        [JsonPropertyName("accuracyRadius")]
        public double AccuracyRadiusMeters { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }

    public enum LocationStatus
    {
        InsideZone = 1,
        OutsideZone = 2,
        Uncertain = 3,
        InvalidLocation = 4
    }
}
