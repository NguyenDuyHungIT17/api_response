using Domain.Entities.Identity;

namespace IdentityServer.Application.Interfaces
{
    public interface IDefaultPasswordService
    {
        Task<string> GenerateDefaultPasswordAsync(User user);
        Task<string> GetDefaultPasswordAsync(User user);
        bool ValidateDefaultPassword(string password, User user);
    }
}
