using System;

namespace Application.Attendance.Models
{
    /// <summary>
    /// Represents a geographic coordinate with latitude and longitude values.
    /// This is an immutable value object that validates coordinate ranges on construction.
    /// </summary>
    public sealed class GeoCoordinate
    {
        public double Latitude { get; }
        public double Longitude { get; }

        public GeoCoordinate(double latitude, double longitude)
        {
            if (latitude < -90 || latitude > 90 || double.IsNaN(latitude) || double.IsInfinity(latitude))
                throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90.");
            if (longitude < -180 || longitude > 180 || double.IsNaN(longitude) || double.IsInfinity(longitude))
                throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180.");

            Latitude = latitude;
            Longitude = longitude;
        }
    }
}
