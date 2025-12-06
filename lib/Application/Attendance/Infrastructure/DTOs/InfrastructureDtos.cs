using System;
using System.Collections.Generic;

namespace Application.Attendance.Infrastructure.DTOs
{
    /// <summary>
    /// Generic paged result wrapper for collections.
    /// </summary>
    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
    }

    /// <summary>
    /// Represents an employee-shift association.
    /// </summary>
    public class ShiftEmployeeDto
    {
        public long Id { get; set; }
        public long EmployeeId { get; set; }
    }

    /// <summary>
    /// Represents a geographic location point in a shift boundary.
    /// </summary>
    public class ShiftLocationDto
    {
        public long ShiftId { get; set; }
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
    }

    /// <summary>
    /// Represents a user with employee association.
    /// </summary>
    public class UserDto
    {
        public long Id { get; set; }
        public long? EmployeeId { get; set; }
        public string? Name { get; set; }
    }

    /// <summary>
    /// Represents a user's authentication token.
    /// </summary>
    public class UserToken
    {
        public Guid Token { get; set; }
    }
}
