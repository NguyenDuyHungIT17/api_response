using Application.interfaces;
using OpenIddict.Abstractions;

namespace Infrastructure.Services
{
    public class ClientManager : IClientManager
    {
        private readonly IOpenIddictApplicationManager _appManager;
        public ClientManager(IOpenIddictApplicationManager appManager)
        {
            _appManager = appManager;
        }

        public async Task<OpenIddictApplicationDescriptor?> FindByClientIdAsync(string clientId)
        {
			try
			{
                var app = await _appManager.FindByClientIdAsync(clientId);
                if (app == null) return null;
                // map to descriptor or custom DTO if needed
                return null;
            }
			catch (Exception ex)
			{

				throw;
			}
        }
    }
}
