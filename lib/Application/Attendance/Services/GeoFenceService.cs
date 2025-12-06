using System;
using System.Collections.Generic;
using System.Linq;
using Application.Attendance.DTOs;
using Application.Attendance.Models;
using Application.Attendance.Services.Interfaces;

namespace Application.Attendance.Services
{
    /// <summary>
    /// Implementation of geofencing validation using Winding Number algorithm
    /// for point-in-polygon detection and Haversine formula for distance calculations.
    /// </summary>
    public sealed class GeoFenceService : IGeoFenceService
    {
        private const double EarthRadiusMeters = 6371000.0;
        private const double MaxAccuracyThresholdMeters = 100.0;
        private const int MinPolygonVertices = 3;

        public LocationStatusResponseDto ValidateLocationInPolygon(
            LocationStatusRequestDto point,
            IReadOnlyList<GeoCoordinate> polygonVertices)
        {
            var response = new LocationStatusResponseDto
            {
                AccuracyRadiusMeters = point.Accuracy
            };

            if (!IsValidCoordinate(point.Latitude, point.Longitude))
            {
                response.Status = LocationStatus.InvalidLocation;
                response.Message = "Invalid coordinates provided.";
                return response;
            }

            if (polygonVertices == null || polygonVertices.Count < MinPolygonVertices)
            {
                response.Status = LocationStatus.InvalidLocation;
                response.Message = $"Polygon must contain at least {MinPolygonVertices} vertices.";
                return response;
            }

            var pointCoord = new GeoCoordinate(point.Latitude, point.Longitude);
            double distanceToBoundary = CalculateDistanceToPolygonBoundary(pointCoord, polygonVertices);
            bool isInsidePolygon = IsPointInPolygonWindingNumber(pointCoord, polygonVertices);

            response.DistanceToBoundaryMeters = Math.Round(distanceToBoundary, 2);
            response.Inside = isInsidePolygon;

            double effectiveAccuracy = Math.Min(point.Accuracy, MaxAccuracyThresholdMeters);

            if (distanceToBoundary <= effectiveAccuracy)
            {
                response.Status = LocationStatus.Uncertain;
                response.Message = $"Location is within {effectiveAccuracy:F1}m accuracy threshold of zone boundary.";
            }
            else if (isInsidePolygon)
            {
                response.Status = LocationStatus.InsideZone;
                response.Message = "Location confirmed inside the designated zone.";
            }
            else
            {
                response.Status = LocationStatus.OutsideZone;
                response.Message = "Location is outside the designated zone.";
            }

            return response;
        }

        private static bool IsPointInPolygonWindingNumber(GeoCoordinate point, IReadOnlyList<GeoCoordinate> polygon)
        {
            int windingNumber = 0;
            int vertexCount = polygon.Count;

            for (int i = 0; i < vertexCount; i++)
            {
                var current = polygon[i];
                var next = polygon[(i + 1) % vertexCount];

                if (current.Latitude <= point.Latitude)
                {
                    if (next.Latitude > point.Latitude)
                    {
                        if (IsLeftOfLine(current, next, point) > 0)
                            windingNumber++;
                    }
                }
                else
                {
                    if (next.Latitude <= point.Latitude)
                    {
                        if (IsLeftOfLine(current, next, point) < 0)
                            windingNumber--;
                    }
                }
            }

            return windingNumber != 0;
        }

        private static double IsLeftOfLine(GeoCoordinate lineStart, GeoCoordinate lineEnd, GeoCoordinate point)
        {
            return (lineEnd.Longitude - lineStart.Longitude) * (point.Latitude - lineStart.Latitude) -
                   (point.Longitude - lineStart.Longitude) * (lineEnd.Latitude - lineStart.Latitude);
        }

        private static double CalculateDistanceToPolygonBoundary(GeoCoordinate point, IReadOnlyList<GeoCoordinate> polygon)
        {
            double minDistance = double.MaxValue;
            int vertexCount = polygon.Count;

            for (int i = 0; i < vertexCount; i++)
            {
                var edgeStart = polygon[i];
                var edgeEnd = polygon[(i + 1) % vertexCount];

                double distance = CalculateDistanceToLineSegment(point, edgeStart, edgeEnd);
                minDistance = Math.Min(minDistance, distance);
            }

            return minDistance;
        }

        private static double CalculateDistanceToLineSegment(
            GeoCoordinate point,
            GeoCoordinate segmentStart,
            GeoCoordinate segmentEnd)
        {
            double segmentLengthSquared = DistanceSquaredPlanar(segmentStart, segmentEnd);

            if (segmentLengthSquared < 1e-10)
                return HaversineDistance(point, segmentStart);

            double t = Math.Max(0, Math.Min(1,
                ((point.Longitude - segmentStart.Longitude) * (segmentEnd.Longitude - segmentStart.Longitude) +
                 (point.Latitude - segmentStart.Latitude) * (segmentEnd.Latitude - segmentStart.Latitude)) /
                segmentLengthSquared));

            var closestPoint = new GeoCoordinate(
                segmentStart.Latitude + t * (segmentEnd.Latitude - segmentStart.Latitude),
                segmentStart.Longitude + t * (segmentEnd.Longitude - segmentStart.Longitude));

            return HaversineDistance(point, closestPoint);
        }

        private static double DistanceSquaredPlanar(GeoCoordinate a, GeoCoordinate b)
        {
            double dLat = a.Latitude - b.Latitude;
            double dLon = a.Longitude - b.Longitude;
            return dLat * dLat + dLon * dLon;
        }

        private static double HaversineDistance(GeoCoordinate point1, GeoCoordinate point2)
        {
            double lat1Rad = DegreesToRadians(point1.Latitude);
            double lat2Rad = DegreesToRadians(point2.Latitude);
            double deltaLatRad = DegreesToRadians(point2.Latitude - point1.Latitude);
            double deltaLonRad = DegreesToRadians(point2.Longitude - point1.Longitude);

            double a = Math.Sin(deltaLatRad / 2) * Math.Sin(deltaLatRad / 2) +
                       Math.Cos(lat1Rad) * Math.Cos(lat2Rad) *
                       Math.Sin(deltaLonRad / 2) * Math.Sin(deltaLonRad / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return EarthRadiusMeters * c;
        }

        private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;

        private static bool IsValidCoordinate(double latitude, double longitude)
        {
            return latitude >= -90 && latitude <= 90 &&
                   longitude >= -180 && longitude <= 180 &&
                   !double.IsNaN(latitude) && !double.IsNaN(longitude) &&
                   !double.IsInfinity(latitude) && !double.IsInfinity(longitude);
        }
    }
}
