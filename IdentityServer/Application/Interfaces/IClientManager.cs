using OpenIddict.Abstractions;

namespace Application.interfaces
{
    public interface IClientManager
    {
        Task<OpenIddictApplicationDescriptor?> FindByClientIdAsync(string clientId);
    }
}
