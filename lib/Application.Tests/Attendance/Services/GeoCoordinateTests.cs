using System;
using Application.Attendance.Models;
using FluentAssertions;
using Xunit;

namespace Application.Tests.Attendance.Services
{
    public class GeoCoordinateTests
    {
        #region Constructor Validation Tests

        [Fact]
        public void Constructor_ValidCoordinates_CreatesInstance()
        {
            // Act
            var coordinate = new GeoCoordinate(25.0, 55.0);

            // Assert
            coordinate.Latitude.Should().Be(25.0);
            coordinate.Longitude.Should().Be(55.0);
        }

        [Theory]
        [InlineData(-90.0, 0.0)]
        [InlineData(90.0, 0.0)]
        [InlineData(0.0, -180.0)]
        [InlineData(0.0, 180.0)]
        [InlineData(0.0, 0.0)]
        [InlineData(-90.0, -180.0)]
        [InlineData(90.0, 180.0)]
        public void Constructor_BoundaryCoordinates_CreatesInstance(double lat, double lon)
        {
            // Act
            var coordinate = new GeoCoordinate(lat, lon);

            // Assert
            coordinate.Latitude.Should().Be(lat);
            coordinate.Longitude.Should().Be(lon);
        }

        [Theory]
        [InlineData(-90.001)]
        [InlineData(90.001)]
        [InlineData(-91.0)]
        [InlineData(91.0)]
        [InlineData(-180.0)]
        [InlineData(180.0)]
        public void Constructor_InvalidLatitude_ThrowsArgumentOutOfRangeException(double lat)
        {
            // Act
            Action act = () => new GeoCoordinate(lat, 0.0);

            // Assert
            act.Should().Throw<ArgumentOutOfRangeException>()
                .WithParameterName("latitude");
        }

        [Theory]
        [InlineData(-180.001)]
        [InlineData(180.001)]
        [InlineData(-181.0)]
        [InlineData(181.0)]
        [InlineData(-360.0)]
        [InlineData(360.0)]
        public void Constructor_InvalidLongitude_ThrowsArgumentOutOfRangeException(double lon)
        {
            // Act
            Action act = () => new GeoCoordinate(0.0, lon);

            // Assert
            act.Should().Throw<ArgumentOutOfRangeException>()
                .WithParameterName("longitude");
        }

        [Fact]
        public void Constructor_NaNLatitude_ThrowsException()
        {
            // Act
            Action act = () => new GeoCoordinate(double.NaN, 0.0);

            // Assert
            act.Should().Throw<ArgumentOutOfRangeException>();
        }

        [Fact]
        public void Constructor_NaNLongitude_ThrowsException()
        {
            // Act
            Action act = () => new GeoCoordinate(0.0, double.NaN);

            // Assert
            act.Should().Throw<ArgumentOutOfRangeException>();
        }

        [Fact]
        public void Constructor_InfinityLatitude_ThrowsException()
        {
            // Act
            Action act = () => new GeoCoordinate(double.PositiveInfinity, 0.0);

            // Assert
            act.Should().Throw<ArgumentOutOfRangeException>();
        }

        [Fact]
        public void Constructor_InfinityLongitude_ThrowsException()
        {
            // Act
            Action act = () => new GeoCoordinate(0.0, double.NegativeInfinity);

            // Assert
            act.Should().Throw<ArgumentOutOfRangeException>();
        }

        #endregion

        #region Precision Tests

        [Fact]
        public void Constructor_HighPrecisionCoordinates_PreservesPrecision()
        {
            // Arrange
            double lat = 25.123456789012345;
            double lon = 55.987654321098765;

            // Act
            var coordinate = new GeoCoordinate(lat, lon);

            // Assert
            coordinate.Latitude.Should().Be(lat);
            coordinate.Longitude.Should().Be(lon);
        }

        [Fact]
        public void Constructor_VerySmallCoordinates_PreservesValue()
        {
            // Arrange
            double lat = 0.000001;
            double lon = 0.000001;

            // Act
            var coordinate = new GeoCoordinate(lat, lon);

            // Assert
            coordinate.Latitude.Should().Be(lat);
            coordinate.Longitude.Should().Be(lon);
        }

        #endregion
    }
}
