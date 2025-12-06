using Application.Attendance.DTOs;
using FluentAssertions;
using System.Text.Json;
using Xunit;

namespace Application.Tests.Attendance.DTOs
{
    public class LocationStatusRequestDtoTests
    {
        [Fact]
        public void Serialization_ValidDto_SerializesCorrectly()
        {
            // Arrange
            var dto = new LocationStatusRequestDto
            {
                Latitude = 25.197300,
                Longitude = 55.274500,
                Accuracy = 10.5
            };

            // Act
            var json = JsonSerializer.Serialize(dto);
            var deserialized = JsonSerializer.Deserialize<LocationStatusRequestDto>(json);

            // Assert
            deserialized.Should().NotBeNull();
            deserialized!.Latitude.Should().Be(25.197300);
            deserialized.Longitude.Should().Be(55.274500);
            deserialized.Accuracy.Should().Be(10.5);
        }

        [Fact]
        public void Deserialization_FromApiFormat_DeserializesCorrectly()
        {
            // Arrange
            var json = @"{""latitude"":25.197300,""longitude"":55.274500,""accuracy"":10.5}";

            // Act
            var dto = JsonSerializer.Deserialize<LocationStatusRequestDto>(json);

            // Assert
            dto.Should().NotBeNull();
            dto!.Latitude.Should().Be(25.197300);
            dto.Longitude.Should().Be(55.274500);
            dto.Accuracy.Should().Be(10.5);
        }

        [Fact]
        public void DefaultValues_AreZero()
        {
            // Arrange & Act
            var dto = new LocationStatusRequestDto();

            // Assert
            dto.Latitude.Should().Be(0);
            dto.Longitude.Should().Be(0);
            dto.Accuracy.Should().Be(0);
        }
    }
}
