using System;

namespace Abp.Application.Services.Dto
{
    /// <summary>
    /// Standard ABP framework paged result request DTO.
    /// </summary>
    public class PagedResultRequestDto
    {
        public int MaxResultCount { get; set; }
        public int SkipCount { get; set; }
    }

    /// <summary>
    /// Standard ABP framework entity DTO with typed key.
    /// </summary>
    public class EntityDto<TKey>
    {
        public TKey Id { get; }

        public EntityDto(TKey id)
        {
            Id = id;
        }
    }
}

namespace Abp.UI
{
    /// <summary>
    /// ABP framework exception that displays user-friendly messages.
    /// </summary>
    public class UserFriendlyException : Exception
    {
        public UserFriendlyException(string message) : base(message) { }
    }
}
