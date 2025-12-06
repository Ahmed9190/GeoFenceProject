using System;
using System.Collections.Generic;
using Application.Attendance.DTOs;
using Application.Attendance.Models;
using Application.Attendance.Services;
using Application.Attendance.Services.Interfaces;
using FluentAssertions;
using Xunit;

namespace Application.Tests.Attendance.Integration
{
    /// <summary>
    /// Integration tests simulating real-world attendance scenarios
    /// </summary>
    public class GeoFenceIntegrationTests
    {
        private readonly IGeoFenceService _sut;

        public GeoFenceIntegrationTests()
        {
            _sut = new GeoFenceService();
        }

        #region Scenario: Office Check-In

        [Fact]
        public void OfficeCheckIn_EmployeeAtDesk_ReturnsInsideZone()
        {
            // Arrange - Office building polygon
            var officePolygon = new List<GeoCoordinate>
            {
                new(25.276987, 55.296249),
                new(25.276987, 55.296849),
                new(25.277587, 55.296849),
                new(25.277587, 55.296249)
            };

            // Employee at their desk
            var request = new LocationStatusRequestDto
            {
                Latitude = 25.277287,
                Longitude = 55.296549,
                Accuracy = 5.0 // Good GPS signal indoors
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, officePolygon);

            // Assert
            result.Inside.Should().BeTrue();
            result.Status.Should().Be(LocationStatus.InsideZone);
        }

        [Fact]
        public void OfficeCheckIn_EmployeeInParkingLot_ReturnsOutsideZone()
        {
            // Arrange - Office building polygon (same as above)
            var officePolygon = new List<GeoCoordinate>
            {
                new(25.276987, 55.296249),
                new(25.276987, 55.296849),
                new(25.277587, 55.296849),
                new(25.277587, 55.296249)
            };

            // Employee in parking lot (outside building)
            var request = new LocationStatusRequestDto
            {
                Latitude = 25.277887,
                Longitude = 55.296549,
                Accuracy = 10.0
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, officePolygon);

            // Assert
            result.Inside.Should().BeFalse();
            result.Status.Should().Be(LocationStatus.OutsideZone);
        }

        [Fact]
        public void OfficeCheckIn_EmployeeAtEntrance_ReturnsUncertain()
        {
            // Arrange - Office building polygon
            var officePolygon = new List<GeoCoordinate>
            {
                new(25.276987, 55.296249),
                new(25.276987, 55.296849),
                new(25.277587, 55.296849),
                new(25.277587, 55.296249)
            };

            // Employee at entrance (on boundary) with typical GPS accuracy
            var request = new LocationStatusRequestDto
            {
                Latitude = 25.276987,
                Longitude = 55.296549,
                Accuracy = 20.0 // Poor GPS signal at building entrance
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, officePolygon);

            // Assert
            result.Status.Should().Be(LocationStatus.Uncertain);
            result.Message.Should().Contain("accuracy threshold");
        }

        #endregion

        #region Scenario: Construction Site

        [Fact]
        public void ConstructionSite_WorkerInActiveZone_ReturnsInside()
        {
            // Arrange - Irregular construction site boundary
            var sitePolygon = new List<GeoCoordinate>
            {
                new(25.100000, 55.200000),
                new(25.100000, 55.203000),
                new(25.101500, 55.204000),
                new(25.103000, 55.203000),
                new(25.103000, 55.200000),
                new(25.101500, 55.199000)
            };

            var request = new LocationStatusRequestDto
            {
                Latitude = 25.101500,
                Longitude = 55.201500,
                Accuracy = 15.0
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, sitePolygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        [Fact]
        public void ConstructionSite_WorkerAtSiteBoundary_HandlesPoorGPS()
        {
            // Arrange - Construction site polygon
            var sitePolygon = new List<GeoCoordinate>
            {
                new(25.100000, 55.200000),
                new(25.100000, 55.203000),
                new(25.103000, 55.203000),
                new(25.103000, 55.200000)
            };

            // Worker near boundary with poor GPS (common on construction sites)
            var request = new LocationStatusRequestDto
            {
                Latitude = 25.100050,
                Longitude = 55.201500,
                Accuracy = 50.0 // Very poor GPS accuracy
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, sitePolygon);

            // Assert
            result.Status.Should().Be(LocationStatus.Uncertain);
        }

        #endregion

        #region Scenario: Multiple Shifts Same Location

        [Fact]
        public void MultipleZones_DifferentFloors_DistinguishedByPolygon()
        {
            // Arrange - Ground floor zone
            var groundFloorPolygon = new List<GeoCoordinate>
            {
                new(25.200000, 55.300000),
                new(25.200000, 55.300500),
                new(25.200500, 55.300500),
                new(25.200500, 55.300000)
            };

            // First floor zone (slightly offset for GPS drift simulation)
            var firstFloorPolygon = new List<GeoCoordinate>
            {
                new(25.200010, 55.300010),
                new(25.200010, 55.300490),
                new(25.200490, 55.300490),
                new(25.200490, 55.300010)
            };

            var request = new LocationStatusRequestDto
            {
                Latitude = 25.200250,
                Longitude = 55.300250,
                Accuracy = 10.0
            };

            // Act
            var groundResult = _sut.ValidateLocationInPolygon(request, groundFloorPolygon);
            var firstFloorResult = _sut.ValidateLocationInPolygon(request, firstFloorPolygon);

            // Assert - Both should show inside (GPS can't distinguish floors)
            groundResult.Inside.Should().BeTrue();
            firstFloorResult.Inside.Should().BeTrue();
        }

        #endregion

        #region Scenario: Remote Work Boundary

        [Fact]
        public void RemoteWork_LargeGeofence_CityWide()
        {
            // Arrange - Large geofence covering entire city
            var cityPolygon = new List<GeoCoordinate>
            {
                new(25.000000, 55.000000),
                new(25.000000, 55.400000),
                new(25.400000, 55.400000),
                new(25.400000, 55.000000)
            };

            var request = new LocationStatusRequestDto
            {
                Latitude = 25.200000,
                Longitude = 55.200000,
                Accuracy = 100.0 // Maximum accuracy threshold
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, cityPolygon);

            // Assert
            result.Inside.Should().BeTrue();
            result.Status.Should().Be(LocationStatus.InsideZone);
        }

        #endregion

        #region Scenario: GPS Drift and Jitter

        [Fact]
        public void GPSDrift_ConsecutiveReadings_AllValid()
        {
            // Arrange - Office polygon
            var officePolygon = new List<GeoCoordinate>
            {
                new(25.200000, 55.300000),
                new(25.200000, 55.300500),
                new(25.200500, 55.300500),
                new(25.200500, 55.300000)
            };

            // Simulate GPS drift - slightly different readings
            var readings = new[]
            {
                new LocationStatusRequestDto { Latitude = 25.200250, Longitude = 55.300250, Accuracy = 5.0 },
                new LocationStatusRequestDto { Latitude = 25.200252, Longitude = 55.300248, Accuracy = 8.0 },
                new LocationStatusRequestDto { Latitude = 25.200248, Longitude = 55.300253, Accuracy = 6.0 },
                new LocationStatusRequestDto { Latitude = 25.200251, Longitude = 55.300249, Accuracy = 7.0 },
                new LocationStatusRequestDto { Latitude = 25.200249, Longitude = 55.300251, Accuracy = 5.5 }
            };

            // Act & Assert
            foreach (var reading in readings)
            {
                var result = _sut.ValidateLocationInPolygon(reading, officePolygon);
                result.Inside.Should().BeTrue($"Reading at {reading.Latitude}, {reading.Longitude} should be inside");
            }
        }

        #endregion

        #region Scenario: International Locations

        [Theory]
        [InlineData("Tokyo", 35.6762, 139.6503)]
        [InlineData("London", 51.5074, -0.1278)]
        [InlineData("New York", 40.7128, -74.0060)]
        [InlineData("Sydney", -33.8688, 151.2093)]
        [InlineData("São Paulo", -23.5505, -46.6333)]
        [InlineData("Cairo", 30.0444, 31.2357)]
        public void InternationalLocations_AllHandledCorrectly(string city, double lat, double lon)
        {
            // Arrange - Create polygon around city center
            var cityPolygon = new List<GeoCoordinate>
            {
                new(lat - 0.01, lon - 0.01),
                new(lat - 0.01, lon + 0.01),
                new(lat + 0.01, lon + 0.01),
                new(lat + 0.01, lon - 0.01)
            };

            var request = new LocationStatusRequestDto
            {
                Latitude = lat,
                Longitude = lon,
                Accuracy = 10.0
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, cityPolygon);

            // Assert
            result.Inside.Should().BeTrue($"Point in {city} center should be inside its polygon");
            result.Status.Should().NotBe(LocationStatus.InvalidLocation);
        }

        #endregion

        #region Scenario: Edge Case - Very Small Zones

        [Fact]
        public void VerySmallZone_SingleRoomSize_HandlesCorrectly()
        {
            // Arrange - Very small polygon (approximately 5m x 5m room)
            var roomPolygon = new List<GeoCoordinate>
            {
                new(25.2000000, 55.3000000),
                new(25.2000000, 55.3000500),
                new(25.2000450, 55.3000500),
                new(25.2000450, 55.3000000)
            };

            // Request at room center with good accuracy
            var request = new LocationStatusRequestDto
            {
                Latitude = 25.2000225,
                Longitude = 55.3000250,
                Accuracy = 3.0
            };

            // Act
            var result = _sut.ValidateLocationInPolygon(request, roomPolygon);

            // Assert
            result.Should().NotBeNull();
            result.Status.Should().NotBe(LocationStatus.InvalidLocation);
        }

        #endregion
    }
}
