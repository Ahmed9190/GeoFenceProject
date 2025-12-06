using System.Collections.Generic;
using Application.Attendance.DTOs;
using Application.Attendance.Models;
using Application.Attendance.Services;
using Application.Attendance.Services.Interfaces;
using FluentAssertions;
using Xunit;

namespace Application.Tests.Attendance.Services
{
    public class HaversineDistanceTests
    {
        private readonly IGeoFenceService _sut;

        public HaversineDistanceTests()
        {
            _sut = new GeoFenceService();
        }

        [Fact]
        public void Distance_SamePoint_ReturnsZero()
        {
            // Arrange
            var polygon = new List<GeoCoordinate>
            {
                new(0.0, 0.0),
                new(0.0, 0.01),
                new(0.01, 0.0)
            };
            var request = new LocationStatusRequestDto
            {
                Latitude = 0.0,
                Longitude = 0.0,
                Accuracy = 1.0
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert - Point at vertex, distance should be near zero
            result.DistanceToBoundaryMeters.Should().BeLessThan(1.0);
        }

        [Fact]
        public void Distance_KnownDistance_OneDegreeLatitude_Approximately111Km()
        {
            // Arrange - Two points 1 degree latitude apart at equator
            // The polygon edge will be at lat 0, and point at lat 1
            var polygon = new List<GeoCoordinate>
            {
                new(0.0, -0.5),
                new(0.0, 0.5),
                new(-0.01, 0.0)
            };
            var request = new LocationStatusRequestDto
            {
                Latitude = 1.0,
                Longitude = 0.0,
                Accuracy = 1.0
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert - 1 degree ≈ 111km
            result.DistanceToBoundaryMeters.Should().BeInRange(110000, 112000);
        }

        [Fact]
        public void Distance_KnownLocations_NewYorkToLondon()
        {
            // This tests the Haversine implementation indirectly
            // NYC: 40.7128° N, 74.0060° W
            // London: 51.5074° N, 0.1278° W
            // Known distance: approximately 5,570 km

            // Arrange - Create a small polygon around London
            var polygon = new List<GeoCoordinate>
            {
                new(51.5074, -0.1278),
                new(51.5074, -0.1268),
                new(51.5084, -0.1268)
            };
            var request = new LocationStatusRequestDto
            {
                Latitude = 40.7128,
                Longitude = -74.0060,
                Accuracy = 1.0
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert - Distance should be approximately 5,570 km (±50km tolerance)
            result.DistanceToBoundaryMeters.Should().BeInRange(5520000, 5620000);
        }

        [Fact]
        public void Distance_AntipodePoints_MaximumDistance()
        {
            // Arrange - Points on opposite sides of Earth
            var polygon = new List<GeoCoordinate>
            {
                new(0.0, 0.0),
                new(0.0, 0.01),
                new(0.01, 0.0)
            };
            var request = new LocationStatusRequestDto
            {
                Latitude = 0.0,
                Longitude = 180.0,
                Accuracy = 1.0
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert - Half Earth circumference ≈ 20,000 km
            result.DistanceToBoundaryMeters.Should().BeGreaterThan(19000000);
        }

        [Theory]
        [InlineData(0.0, 0.0, 0.001, 0.0, 111)] // 0.001 degrees latitude ≈ 111m
        [InlineData(0.0, 0.0, 0.0, 0.001, 111)] // 0.001 degrees longitude at equator ≈ 111m
        [InlineData(45.0, 0.0, 45.001, 0.0, 111)] // Same at 45° latitude
        public void Distance_SmallDistances_AccurateToMeters(
            double lat1, double lon1, double lat2, double lon2, double expectedMeters)
        {
            // Arrange
            var polygon = new List<GeoCoordinate>
            {
                new(lat1, lon1),
                new(lat1, lon1 + 0.0001),
                new(lat1 + 0.0001, lon1)
            };
            var request = new LocationStatusRequestDto
            {
                Latitude = lat2,
                Longitude = lon2,
                Accuracy = 1.0
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert - Allow 20% tolerance for small distance calculations
            result.DistanceToBoundaryMeters.Should().BeInRange(
                expectedMeters * 0.8,
                expectedMeters * 1.2);
        }
    }
}
