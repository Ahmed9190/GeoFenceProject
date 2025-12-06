# GeoFence Attendance System

A .NET 9.0 geofencing-based attendance management system with location validation using Winding Number algorithm and Haversine distance calculations.

## Features

- **Geofence Validation**: Validates employee location against designated work zones using the Winding Number point-in-polygon algorithm
- **GPS Accuracy Handling**: Accounts for GPS uncertainty when determining location status (inside, outside, or uncertain)
- **Attendance Management**: Full check-in/check-out functionality with location verification
- **Distance Calculation**: Haversine formula for accurate geographical distance calculations
- **ABP Framework Compatible**: Response format matches ABP framework conventions

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/Attendance/CheckIn` | Records employee check-in with location validation |
| POST | `/api/Attendance/CheckOut` | Records employee check-out with duration calculation |
| GET | `/api/Attendance/GetTodayAttendance` | Gets today's attendance record |
| GET | `/api/Attendance/GetHistory` | Gets paginated history with date/keyword filters |
| POST | `/api/Attendance/GetLocationStatus` | Validates location against geofence |

## Project Structure

```
lib/
├── Application/
│   └── Attendance/
│       ├── Controllers/          # API endpoints
│       ├── DTOs/                 # Data transfer objects
│       ├── Infrastructure/       # Repositories and external service interfaces
│       ├── Models/               # Domain models (GeoCoordinate)
│       └── Services/             # Business logic
└── Application.Tests/
    └── Attendance/
        ├── Benchmarks/           # Performance tests
        ├── DTOs/                 # DTO serialization tests
        ├── Integration/          # Integration tests
        └── Services/             # Unit tests
```

## Architecture

This project follows **Clean Architecture** principles:

- **Controllers**: Thin HTTP layer, delegates to services
- **Services**: Business logic layer with interfaces for testability
- **Infrastructure**: Data access layer with repository interfaces
- **Models**: Domain value objects with validation

## Algorithms

### Winding Number Algorithm
Used for point-in-polygon detection. More robust than ray-casting for complex polygons.

### Haversine Formula
Calculates great-circle distances between geographic coordinates, accounting for Earth's curvature.

## Building

```bash
dotnet build
```

## Testing

```bash
dotnet test
```

**Current test coverage: 140 tests**

## Requirements

- .NET 9.0 SDK

## License

MIT
