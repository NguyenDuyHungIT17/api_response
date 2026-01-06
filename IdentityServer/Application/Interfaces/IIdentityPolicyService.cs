using Application.Responses;
using Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;

namespace Application.Interfaces
{
    public interface IIdentityPolicyService
    {
        Task<IdentityPolicy> GetSettingsAsync();
        Task<IdentityPolicy> UpdateSettingsAsync(IdentityPolicy settings);     
    }
}
