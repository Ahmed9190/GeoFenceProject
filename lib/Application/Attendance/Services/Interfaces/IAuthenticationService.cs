using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Application.Attendance.Services.Interfaces
{
    /// <summary>
    /// Provides authentication validation services for the attendance module.
    /// </summary>
    public interface IAuthenticationService
    {
        /// <summary>
        /// Validates the user's authentication based on their claims.
        /// </summary>
        /// <param name="claimsPrincipal">The claims principal from the HTTP context.</param>
        /// <exception cref="Abp.UI.UserFriendlyException">Thrown when authentication fails.</exception>
        Task ValidateUserAuthenticationAsync(ClaimsPrincipal? claimsPrincipal);
    }
}
