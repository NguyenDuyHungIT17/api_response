namespace IdentityServer.Application.Interfaces
{
    public interface ITwoFactorService
    {
        Task<bool> VerifyTwoFactorCodeAsync(string userId, string code);
        Task<int> GetRemainingAttemptsAsync(string userId);
    }
}
