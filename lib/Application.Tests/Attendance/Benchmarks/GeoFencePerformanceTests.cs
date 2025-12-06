using System;
using System.Collections.Generic;
using System.Diagnostics;
using Application.Attendance.DTOs;
using Application.Attendance.Models;
using Application.Attendance.Services;
using Application.Attendance.Services.Interfaces;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace Application.Tests.Attendance.Benchmarks
{
    public class GeoFencePerformanceTests
    {
        private readonly IGeoFenceService _sut;
        private readonly ITestOutputHelper _output;

        public GeoFencePerformanceTests(ITestOutputHelper output)
        {
            _sut = new GeoFenceService();
            _output = output;
        }

        [Fact]
        public void Performance_SimplePolygon_1000Calls_Under100ms()
        {
            // Arrange
            var polygon = new List<GeoCoordinate>
            {
                new(0.0, 0.0),
                new(0.0, 1.0),
                new(1.0, 1.0),
                new(1.0, 0.0)
            };

            var request = new LocationStatusRequestDto
            {
                Latitude = 0.5,
                Longitude = 0.5,
                Accuracy = 10.0
            };

            // Warmup
            _sut.ValidateLocationInPolygon(request, polygon);

            // Act
            var stopwatch = Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++)
            {
                _sut.ValidateLocationInPolygon(request, polygon);
            }
            stopwatch.Stop();

            // Assert
            _output.WriteLine($"1000 simple polygon checks: {stopwatch.ElapsedMilliseconds}ms");
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(100);
        }

        [Fact]
        public void Performance_ComplexPolygon50Vertices_1000Calls_Under500ms()
        {
            // Arrange - Create 50-vertex polygon
            var polygon = new List<GeoCoordinate>();
            for (int i = 0; i < 50; i++)
            {
                double angle = i * 7.2 * Math.PI / 180;
                polygon.Add(new GeoCoordinate(
                    Math.Sin(angle) * 0.1,
                    Math.Cos(angle) * 0.1));
            }

            var request = new LocationStatusRequestDto
            {
                Latitude = 0.0,
                Longitude = 0.0,
                Accuracy = 10.0
            };

            // Warmup
            _sut.ValidateLocationInPolygon(request, polygon);

            // Act
            var stopwatch = Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++)
            {
                _sut.ValidateLocationInPolygon(request, polygon);
            }
            stopwatch.Stop();

            // Assert
            _output.WriteLine($"1000 complex polygon (50 vertices) checks: {stopwatch.ElapsedMilliseconds}ms");
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(500);
        }

        [Fact]
        public void Performance_VeryComplexPolygon200Vertices_1000Calls_Under2000ms()
        {
            // Arrange - Create 200-vertex polygon
            var polygon = new List<GeoCoordinate>();
            for (int i = 0; i < 200; i++)
            {
                double angle = i * 1.8 * Math.PI / 180;
                polygon.Add(new GeoCoordinate(
                    Math.Sin(angle) * 0.1,
                    Math.Cos(angle) * 0.1));
            }

            var request = new LocationStatusRequestDto
            {
                Latitude = 0.0,
                Longitude = 0.0,
                Accuracy = 10.0
            };

            // Warmup
            _sut.ValidateLocationInPolygon(request, polygon);

            // Act
            var stopwatch = Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++)
            {
                _sut.ValidateLocationInPolygon(request, polygon);
            }
            stopwatch.Stop();

            // Assert
            _output.WriteLine($"1000 very complex polygon (200 vertices) checks: {stopwatch.ElapsedMilliseconds}ms");
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(2000);
        }

        [Fact]
        public async System.Threading.Tasks.Task Performance_ConcurrentAccess_NoDeadlocks()
        {
            // Arrange
            var polygon = new List<GeoCoordinate>
            {
                new(0.0, 0.0),
                new(0.0, 1.0),
                new(1.0, 1.0),
                new(1.0, 0.0)
            };

            var tasks = new System.Threading.Tasks.Task[10];
            var results = new System.Collections.Concurrent.ConcurrentBag<LocationStatusResponseDto>();

            // Act
            for (int t = 0; t < 10; t++)
            {
                int taskId = t;
                tasks[t] = System.Threading.Tasks.Task.Run(() =>
                {
                    for (int i = 0; i < 100; i++)
                    {
                        var request = new LocationStatusRequestDto
                        {
                            Latitude = 0.5 + (taskId * 0.01),
                            Longitude = 0.5 + (i * 0.001),
                            Accuracy = 10.0
                        };
                        results.Add(_sut.ValidateLocationInPolygon(request, polygon));
                    }
                });
            }

            await System.Threading.Tasks.Task.WhenAll(tasks);

            // Assert
            results.Should().HaveCount(1000);
            results.Should().OnlyContain(r => r != null);
        }

        [Fact]
        public void Memory_NoMemoryLeaks_AfterManyIterations()
        {
            // Arrange
            var polygon = new List<GeoCoordinate>
            {
                new(0.0, 0.0),
                new(0.0, 1.0),
                new(1.0, 1.0),
                new(1.0, 0.0)
            };

            // Force GC and get baseline
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long initialMemory = GC.GetTotalMemory(true);

            // Act - Run many iterations
            for (int i = 0; i < 10000; i++)
            {
                var request = new LocationStatusRequestDto
                {
                    Latitude = 0.5,
                    Longitude = 0.5,
                    Accuracy = 10.0
                };
                _ = _sut.ValidateLocationInPolygon(request, polygon);
            }

            // Force GC and measure
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long finalMemory = GC.GetTotalMemory(true);

            // Assert - Memory should not grow significantly
            long memoryGrowth = finalMemory - initialMemory;
            _output.WriteLine($"Memory growth after 10000 iterations: {memoryGrowth / 1024.0:F2} KB");
            
            // Allow for some temporary allocations (1MB max growth)
            memoryGrowth.Should().BeLessThan(1024 * 1024);
        }
    }
}
