using Application.Responses;

namespace IdentityServer.Application.Interfaces
{
    public interface IMfaTokenService
    {
        Task<string> GenerateMfaTokenAsync(string userId, string clientId, string scope);
        Task<MfaTokenData> ValidateMfaTokenAsync(string mfaToken);
        Task InvalidateMfaTokenAsync(string mfaToken);
    }

}
