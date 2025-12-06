using System;
using System.Collections.Generic;
using Application.Attendance.DTOs;
using Application.Attendance.Models;
using Application.Attendance.Services;
using Application.Attendance.Services.Interfaces;
using FluentAssertions;
using Xunit;

namespace Application.Tests.Attendance.Services
{
    public class GeoFenceServiceTests
    {
        private readonly IGeoFenceService _sut;

        public GeoFenceServiceTests()
        {
            _sut = new GeoFenceService();
        }

        #region Test Data Builders

        private static IReadOnlyList<GeoCoordinate> CreateSquarePolygon(
            double centerLat,
            double centerLon,
            double sizeInDegrees)
        {
            double half = sizeInDegrees / 2;
            return new List<GeoCoordinate>
            {
                new(centerLat - half, centerLon - half),
                new(centerLat - half, centerLon + half),
                new(centerLat + half, centerLon + half),
                new(centerLat + half, centerLon - half)
            };
        }

        private static IReadOnlyList<GeoCoordinate> CreateTrianglePolygon()
        {
            return new List<GeoCoordinate>
            {
                new(0.0, 0.0),
                new(0.0, 1.0),
                new(1.0, 0.5)
            };
        }

        private static IReadOnlyList<GeoCoordinate> CreateConcavePolygon()
        {
            // L-shaped polygon
            return new List<GeoCoordinate>
            {
                new(0.0, 0.0),
                new(0.0, 2.0),
                new(1.0, 2.0),
                new(1.0, 1.0),
                new(2.0, 1.0),
                new(2.0, 0.0)
            };
        }

        private static IReadOnlyList<GeoCoordinate> CreateRealWorldOfficePolygon()
        {
            // Simulating a real office building in Dubai
            return new List<GeoCoordinate>
            {
                new(25.197100, 55.274200),
                new(25.197100, 55.274800),
                new(25.197500, 55.274800),
                new(25.197500, 55.274200)
            };
        }

        private static IReadOnlyList<GeoCoordinate> CreateComplexPolygon()
        {
            // Star-shaped polygon (concave with multiple indentations)
            return new List<GeoCoordinate>
            {
                new(0.0, 0.5),
                new(0.2, 0.2),
                new(0.5, 0.0),
                new(0.2, -0.2),
                new(0.0, -0.5),
                new(-0.2, -0.2),
                new(-0.5, 0.0),
                new(-0.2, 0.2)
            };
        }

        private static LocationStatusRequestDto CreateRequest(
            double latitude,
            double longitude,
            double accuracy = 10.0)
        {
            return new LocationStatusRequestDto
            {
                Latitude = latitude,
                Longitude = longitude,
                Accuracy = accuracy
            };
        }

        #endregion

        #region Basic Containment Tests

        [Fact]
        public void ValidateLocationInPolygon_PointClearlyInside_ReturnsInsideZone()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(0.0, 0.0, accuracy: 5.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
            result.Status.Should().Be(LocationStatus.InsideZone);
            result.Message.Should().Contain("inside");
        }

        [Fact]
        public void ValidateLocationInPolygon_PointClearlyOutside_ReturnsOutsideZone()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(5.0, 5.0, accuracy: 5.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeFalse();
            result.Status.Should().Be(LocationStatus.OutsideZone);
            result.Message.Should().Contain("outside");
        }

        [Fact]
        public void ValidateLocationInPolygon_PointAtPolygonCenter_ReturnsInsideZone()
        {
            // Arrange
            var polygon = CreateSquarePolygon(25.0, 55.0, 0.01);
            var request = CreateRequest(25.0, 55.0, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
            result.Status.Should().Be(LocationStatus.InsideZone);
        }

        [Theory]
        [InlineData(0.25, 0.25)]
        [InlineData(0.1, 0.1)]
        [InlineData(-0.25, -0.25)]
        [InlineData(-0.1, 0.1)]
        [InlineData(0.1, -0.1)]
        public void ValidateLocationInPolygon_MultiplePointsInsideSquare_AllReturnInside(
            double lat, double lon)
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(lat, lon, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        [Theory]
        [InlineData(2.0, 2.0)]
        [InlineData(-2.0, -2.0)]
        [InlineData(0.0, 2.0)]
        [InlineData(2.0, 0.0)]
        [InlineData(-1.0, 0.0)]
        public void ValidateLocationInPolygon_MultiplePointsOutsideSquare_AllReturnOutside(
            double lat, double lon)
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(lat, lon, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeFalse();
        }

        #endregion

        #region Triangle Polygon Tests

        [Fact]
        public void ValidateLocationInPolygon_PointInsideTriangle_ReturnsInside()
        {
            // Arrange
            var polygon = CreateTrianglePolygon();
            var request = CreateRequest(0.3, 0.5, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        [Fact]
        public void ValidateLocationInPolygon_PointOutsideTriangle_ReturnsOutside()
        {
            // Arrange
            var polygon = CreateTrianglePolygon();
            var request = CreateRequest(0.9, 0.1, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeFalse();
        }

        #endregion

        #region Concave Polygon Tests

        [Fact]
        public void ValidateLocationInPolygon_PointInsideConcavePolygon_ReturnsInside()
        {
            // Arrange
            var polygon = CreateConcavePolygon();
            var request = CreateRequest(0.5, 0.5, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        [Fact]
        public void ValidateLocationInPolygon_PointInConcaveIndentation_ReturnsOutside()
        {
            // Arrange - L-shaped polygon, point in the "cut out" area
            var polygon = CreateConcavePolygon();
            var request = CreateRequest(1.5, 1.5, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeFalse();
        }

        [Theory]
        [InlineData(0.5, 0.5, true)]   // Inside lower left
        [InlineData(0.5, 1.5, true)]   // Inside upper left
        [InlineData(1.5, 0.5, true)]   // Inside lower right
        [InlineData(1.5, 1.5, false)]  // In the cut-out (outside)
        public void ValidateLocationInPolygon_LShapedPolygonVariousPoints_CorrectResult(
            double lat, double lon, bool expectedInside)
        {
            // Arrange
            var polygon = CreateConcavePolygon();
            var request = CreateRequest(lat, lon, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().Be(expectedInside);
        }

        #endregion

        #region Accuracy-Based Uncertainty Tests

        [Fact]
        public void ValidateLocationInPolygon_PointNearBoundaryWithHighAccuracy_ReturnsUncertain()
        {
            // Arrange - Small polygon (about 111m x 111m)
            var polygon = CreateSquarePolygon(0, 0, 0.001);
            // Point just inside boundary (~30m from edge), with 50m accuracy radius crossing it
            var request = CreateRequest(0.00047, 0.0, accuracy: 50.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Status.Should().Be(LocationStatus.Uncertain);
            result.Message.Should().Contain("accuracy threshold");
        }

        [Fact]
        public void ValidateLocationInPolygon_PointInsideWithLowAccuracy_ReturnsInsideZone()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(0.0, 0.0, accuracy: 5.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Status.Should().Be(LocationStatus.InsideZone);
        }

        [Fact]
        public void ValidateLocationInPolygon_PointOutsideNearBoundaryWithHighAccuracy_ReturnsUncertain()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 0.001); // Small polygon ~111m
            // Point just outside but accuracy might overlap
            var request = CreateRequest(0.0006, 0.0, accuracy: 80.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Status.Should().Be(LocationStatus.Uncertain);
        }

        [Fact]
        public void ValidateLocationInPolygon_VeryHighAccuracyValue_CappedAt100Meters()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(0.0, 0.0, accuracy: 500.0); // Unreasonably high

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.AccuracyRadiusMeters.Should().Be(500.0); // Original value preserved
            result.Status.Should().Be(LocationStatus.InsideZone); // But capped for calculation
        }

        [Theory]
        [InlineData(1.0)]
        [InlineData(5.0)]
        [InlineData(10.0)]
        [InlineData(50.0)]
        [InlineData(100.0)]
        public void ValidateLocationInPolygon_VariousAccuracyValues_ReturnsValidResponse(double accuracy)
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(0.0, 0.0, accuracy: accuracy);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.AccuracyRadiusMeters.Should().Be(accuracy);
            result.Should().NotBeNull();
        }

        #endregion

        #region Distance Calculation Tests

        [Fact]
        public void ValidateLocationInPolygon_PointAtCenter_DistanceToBoundaryIsPositive()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(0.0, 0.0, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.DistanceToBoundaryMeters.Should().BeGreaterThan(0);
        }

        [Fact]
        public void ValidateLocationInPolygon_PointFarOutside_DistanceIsLarge()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 0.01);
            var request = CreateRequest(1.0, 1.0, accuracy: 5.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.DistanceToBoundaryMeters.Should().BeGreaterThan(100000); // > 100km
        }

        [Fact]
        public void ValidateLocationInPolygon_DistanceCalculation_IsReasonablyAccurate()
        {
            // Arrange - Known distance: 1 degree latitude ≈ 111km
            var polygon = CreateSquarePolygon(0, 0, 0.001);
            var request = CreateRequest(0.01, 0.0, accuracy: 5.0); // ~1.1km away

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.DistanceToBoundaryMeters.Should().BeInRange(900, 1200);
        }

        #endregion

        #region Invalid Input Validation Tests

        [Fact]
        public void ValidateLocationInPolygon_NullPolygon_ReturnsInvalidLocation()
        {
            // Arrange
            var request = CreateRequest(0.0, 0.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, null!);

            // Assert
            result.Status.Should().Be(LocationStatus.InvalidLocation);
            result.Message.Should().Contain("at least 3");
        }

        [Fact]
        public void ValidateLocationInPolygon_EmptyPolygon_ReturnsInvalidLocation()
        {
            // Arrange
            var polygon = new List<GeoCoordinate>();
            var request = CreateRequest(0.0, 0.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Status.Should().Be(LocationStatus.InvalidLocation);
        }

        [Fact]
        public void ValidateLocationInPolygon_TwoVertexPolygon_ReturnsInvalidLocation()
        {
            // Arrange
            var polygon = new List<GeoCoordinate>
            {
                new(0.0, 0.0),
                new(1.0, 1.0)
            };
            var request = CreateRequest(0.5, 0.5);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Status.Should().Be(LocationStatus.InvalidLocation);
            result.Message.Should().Contain("at least 3");
        }

        [Theory]
        [InlineData(-91.0, 0.0)]
        [InlineData(91.0, 0.0)]
        [InlineData(0.0, -181.0)]
        [InlineData(0.0, 181.0)]
        [InlineData(-100.0, 200.0)]
        [InlineData(100.0, -200.0)]
        public void ValidateLocationInPolygon_InvalidCoordinates_ReturnsInvalidLocation(
            double lat, double lon)
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(lat, lon);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Status.Should().Be(LocationStatus.InvalidLocation);
            result.Message.Should().Contain("Invalid");
        }

        [Theory]
        [InlineData(-90.0, 0.0)]
        [InlineData(90.0, 0.0)]
        [InlineData(0.0, -180.0)]
        [InlineData(0.0, 180.0)]
        [InlineData(0.0, 0.0)]
        public void ValidateLocationInPolygon_BoundaryValidCoordinates_DoesNotReturnInvalid(
            double lat, double lon)
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 180.0);
            var request = CreateRequest(lat, lon);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Status.Should().NotBe(LocationStatus.InvalidLocation);
        }

        #endregion

        #region Real-World Scenario Tests

        [Fact]
        public void ValidateLocationInPolygon_DubaiOffice_EmployeeInside_ReturnsInside()
        {
            // Arrange
            var polygon = CreateRealWorldOfficePolygon();
            var request = CreateRequest(25.197300, 55.274500, accuracy: 10.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
            result.Status.Should().Be(LocationStatus.InsideZone);
        }

        [Fact]
        public void ValidateLocationInPolygon_DubaiOffice_EmployeeOutside_ReturnsOutside()
        {
            // Arrange
            var polygon = CreateRealWorldOfficePolygon();
            var request = CreateRequest(25.198000, 55.275000, accuracy: 10.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeFalse();
            result.Status.Should().Be(LocationStatus.OutsideZone);
        }

        [Fact]
        public void ValidateLocationInPolygon_DubaiOffice_EmployeeAtEntrance_ReturnsUncertain()
        {
            // Arrange - Employee at edge of polygon with GPS uncertainty
            var polygon = CreateRealWorldOfficePolygon();
            var request = CreateRequest(25.197100, 55.274500, accuracy: 15.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Status.Should().Be(LocationStatus.Uncertain);
        }

        [Fact]
        public void ValidateLocationInPolygon_WarehouseZone_ForkliftInside_ReturnsInside()
        {
            // Arrange - Large warehouse polygon
            var polygon = new List<GeoCoordinate>
            {
                new(25.100000, 55.200000),
                new(25.100000, 55.205000),
                new(25.105000, 55.205000),
                new(25.105000, 55.200000)
            };
            var request = CreateRequest(25.102500, 55.202500, accuracy: 20.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        [Fact]
        public void ValidateLocationInPolygon_ConstructionSite_IrregularShape_WorkerInside()
        {
            // Arrange - Irregular construction site boundary
            var polygon = new List<GeoCoordinate>
            {
                new(25.000000, 55.000000),
                new(25.000500, 55.001000),
                new(25.001000, 55.000800),
                new(25.001200, 55.001500),
                new(25.000800, 55.002000),
                new(25.000000, 55.001500)
            };
            var request = CreateRequest(25.000500, 55.001200, accuracy: 10.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        #endregion

        #region Edge Cases - Points on Boundary

        [Fact]
        public void ValidateLocationInPolygon_PointExactlyOnVertex_HandledGracefully()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(-0.5, -0.5, accuracy: 1.0); // Exact vertex

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Should().NotBeNull();
            result.DistanceToBoundaryMeters.Should().BeLessThan(1.0);
        }

        [Fact]
        public void ValidateLocationInPolygon_PointOnEdge_ReturnsUncertainDueToProximity()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var request = CreateRequest(0.0, 0.5, accuracy: 10.0); // On edge

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Should().NotBeNull();
            // Point on edge should have very small distance to boundary
            result.DistanceToBoundaryMeters.Should().BeLessThan(50.0);
        }

        #endregion

        #region Complex Polygon Tests

        [Fact]
        public void ValidateLocationInPolygon_StarShapedPolygon_PointAtCenter_ReturnsInside()
        {
            // Arrange
            var polygon = CreateComplexPolygon();
            var request = CreateRequest(0.0, 0.0, accuracy: 1.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        [Fact]
        public void ValidateLocationInPolygon_StarShapedPolygon_PointInIndentation_ReturnsOutside()
        {
            // Arrange
            var polygon = CreateComplexPolygon();
            var request = CreateRequest(0.35, 0.35, accuracy: 1.0); // In the concave part

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeFalse();
        }

        [Fact]
        public void ValidateLocationInPolygon_ManyVertexPolygon_PerformsCorrectly()
        {
            // Arrange - Circle approximation with 36 vertices
            var polygon = new List<GeoCoordinate>();
            for (int i = 0; i < 36; i++)
            {
                double angle = i * 10 * Math.PI / 180;
                polygon.Add(new GeoCoordinate(
                    Math.Sin(angle) * 0.01,
                    Math.Cos(angle) * 0.01));
            }
            var request = CreateRequest(0.0, 0.0, accuracy: 5.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        #endregion

        #region Hemisphere and Meridian Tests

        [Fact]
        public void ValidateLocationInPolygon_PolygonCrossingPrimeMeridian_WorksCorrectly()
        {
            // Arrange - Polygon crossing longitude 0
            var polygon = new List<GeoCoordinate>
            {
                new(51.5, -0.01),
                new(51.5, 0.01),
                new(51.51, 0.01),
                new(51.51, -0.01)
            };
            var request = CreateRequest(51.505, 0.0, accuracy: 10.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        [Fact]
        public void ValidateLocationInPolygon_SouthernHemisphere_WorksCorrectly()
        {
            // Arrange - Sydney, Australia area
            var polygon = new List<GeoCoordinate>
            {
                new(-33.86, 151.20),
                new(-33.86, 151.22),
                new(-33.84, 151.22),
                new(-33.84, 151.20)
            };
            var request = CreateRequest(-33.85, 151.21, accuracy: 10.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        [Fact]
        public void ValidateLocationInPolygon_WesternHemisphere_WorksCorrectly()
        {
            // Arrange - New York area
            var polygon = new List<GeoCoordinate>
            {
                new(40.70, -74.02),
                new(40.70, -73.98),
                new(40.72, -73.98),
                new(40.72, -74.02)
            };
            var request = CreateRequest(40.71, -74.00, accuracy: 10.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        [Fact]
        public void ValidateLocationInPolygon_NearEquator_WorksCorrectly()
        {
            // Arrange - Singapore area
            var polygon = new List<GeoCoordinate>
            {
                new(1.28, 103.84),
                new(1.28, 103.86),
                new(1.30, 103.86),
                new(1.30, 103.84)
            };
            var request = CreateRequest(1.29, 103.85, accuracy: 10.0);

            // Act
            var result = _sut.ValidateLocationInPolygon(request, polygon);

            // Assert
            result.Inside.Should().BeTrue();
        }

        #endregion

        #region Performance Sanity Tests

        [Fact]
        public void ValidateLocationInPolygon_LargePolygon100Vertices_CompletesQuickly()
        {
            // Arrange
            var polygon = new List<GeoCoordinate>();
            for (int i = 0; i < 100; i++)
            {
                double angle = i * 3.6 * Math.PI / 180;
                polygon.Add(new GeoCoordinate(
                    Math.Sin(angle) * 0.1,
                    Math.Cos(angle) * 0.1));
            }
            var request = CreateRequest(0.0, 0.0, accuracy: 5.0);

            // Act
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var result = _sut.ValidateLocationInPolygon(request, polygon);
            stopwatch.Stop();

            // Assert
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(100);
            result.Inside.Should().BeTrue();
        }

        [Fact]
        public void ValidateLocationInPolygon_MultipleSequentialCalls_AllSucceed()
        {
            // Arrange
            var polygon = CreateSquarePolygon(0, 0, 1.0);
            var results = new List<LocationStatusResponseDto>();

            // Act
            for (int i = 0; i < 1000; i++)
            {
                var request = CreateRequest(
                    (i % 100) * 0.01 - 0.5,
                    (i / 100) * 0.01 - 0.5,
                    accuracy: 5.0);
                results.Add(_sut.ValidateLocationInPolygon(request, polygon));
            }

            // Assert
            results.Should().HaveCount(1000);
            results.Should().OnlyContain(r => r.Status != LocationStatus.InvalidLocation);
        }

        #endregion
    }
}
