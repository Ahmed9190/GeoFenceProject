using Application.Attendance.DTOs;
using Application.Attendance.Models;
using System.Collections.Generic;

namespace Application.Attendance.Services.Interfaces
{
    /// <summary>
    /// Provides geofencing validation services for location-based attendance tracking.
    /// </summary>
    public interface IGeoFenceService
    {
        /// <summary>
        /// Validates whether a given location point is within a specified polygon boundary.
        /// </summary>
        /// <param name="point">The location request containing latitude, longitude, and GPS accuracy.</param>
        /// <param name="polygonVertices">The vertices defining the geofence polygon boundary.</param>
        /// <returns>A response indicating whether the location is inside, outside, or uncertain relative to the zone.</returns>
        LocationStatusResponseDto ValidateLocationInPolygon(
            LocationStatusRequestDto point,
            IReadOnlyList<GeoCoordinate> polygonVertices);
    }
}
