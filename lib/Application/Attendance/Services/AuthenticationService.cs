using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Application.Attendance.Infrastructure;
using Application.Attendance.Services.Interfaces;
using Abp.UI;

namespace Application.Attendance.Services
{
    /// <summary>
    /// Implementation of authentication validation service.
    /// This service encapsulates repository access for proper layered architecture.
    /// </summary>
    public sealed class AuthenticationService : IAuthenticationService
    {
        private readonly IDashboardRepository _dashboardRepository;

        public AuthenticationService(IDashboardRepository dashboardRepository)
        {
            _dashboardRepository = dashboardRepository;
        }

        public async Task ValidateUserAuthenticationAsync(ClaimsPrincipal? claimsPrincipal)
        {
            var userIdClaim = claimsPrincipal?.Claims?
                .FirstOrDefault(c => c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
                throw new UserFriendlyException("Authentication required. Please sign in.");

            var tokenClaim = claimsPrincipal?.Claims?
                .FirstOrDefault(c => c.Type == "TokenVersion")?.Value;

            if (string.IsNullOrEmpty(tokenClaim))
                throw new UserFriendlyException("Invalid session. Please sign in again.");

            var serverToken = await _dashboardRepository.GetUserToken(int.Parse(userIdClaim));

            if (serverToken.Token != Guid.Parse(tokenClaim))
                throw new UserFriendlyException("Session expired. Please sign in again.");
        }
    }
}
