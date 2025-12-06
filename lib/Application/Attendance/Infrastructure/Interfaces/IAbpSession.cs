namespace Application.Attendance.Infrastructure
{
    /// <summary>
    /// Provides access to the current user's session information.
    /// In production, this would be provided by the ABP framework.
    /// </summary>
    public interface IAbpSession
    {
        long? UserId { get; }
        int? TenantId { get; }
    }
}
