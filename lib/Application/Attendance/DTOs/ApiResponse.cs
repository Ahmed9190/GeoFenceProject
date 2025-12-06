using System;
using System.Text.Json.Serialization;

namespace Application.Attendance.DTOs
{
    /// <summary>
    /// Standard ABP-style API response wrapper for all endpoints.
    /// </summary>
    /// <typeparam name="T">The type of the result payload.</typeparam>
    public class AbpApiResponse<T>
    {
        [JsonPropertyName("result")]
        public T? Result { get; set; }

        [JsonPropertyName("targetUrl")]
        public string? TargetUrl { get; set; }

        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("error")]
        public AbpErrorInfo? Error { get; set; }

        [JsonPropertyName("unAuthorizedRequest")]
        public bool UnAuthorizedRequest { get; set; }

        [JsonPropertyName("__abp")]
        public bool Abp { get; set; } = true;

        public static AbpApiResponse<T> CreateSuccess(T result)
        {
            return new AbpApiResponse<T>
            {
                Result = result,
                Success = true,
                UnAuthorizedRequest = false
            };
        }

        public static AbpApiResponse<T> CreateError(string message, int code = 0)
        {
            return new AbpApiResponse<T>
            {
                Success = false,
                Error = new AbpErrorInfo { Message = message, Code = code }
            };
        }

        public static AbpApiResponse<T> CreateUnauthorized(string message = "Unauthorized request")
        {
            return new AbpApiResponse<T>
            {
                Success = false,
                UnAuthorizedRequest = true,
                Error = new AbpErrorInfo { Message = message, Code = 401 }
            };
        }
    }

    /// <summary>
    /// ABP-style error information.
    /// </summary>
    public class AbpErrorInfo
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("details")]
        public string? Details { get; set; }

        [JsonPropertyName("validationErrors")]
        public List<AbpValidationError>? ValidationErrors { get; set; }
    }

    /// <summary>
    /// ABP-style validation error.
    /// </summary>
    public class AbpValidationError
    {
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("members")]
        public List<string>? Members { get; set; }
    }
}
