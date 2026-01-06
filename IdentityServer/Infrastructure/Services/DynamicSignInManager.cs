using Application.Interfaces;
using Domain.Entities.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace IdentityServer.Infrastructure.Services
{
    public class DynamicSignInManager : SignInManager<User>
    {
        private readonly IIdentityPolicyService _settingsService;
        private readonly DynamicUserManager _dynamicUserManager;

        public DynamicSignInManager(
            DynamicUserManager userManager,
            IHttpContextAccessor contextAccessor,
            IUserClaimsPrincipalFactory<User> claimsFactory,
            IOptions<IdentityOptions> optionsAccessor,
            ILogger<SignInManager<User>> logger,
            IAuthenticationSchemeProvider schemes,
            IUserConfirmation<User> confirmation,
            IIdentityPolicyService settingsService)
            : base(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
        {
            _settingsService = settingsService;
            _dynamicUserManager = userManager;
        }

        // Override PreSignInCheck để check email/phone confirmation từ DB
        protected override async Task<SignInResult> PreSignInCheck(User user)
        {
            // ĐỌC SETTINGS TỪ DB
            var settings = await _settingsService.GetSettingsAsync();

            if (!await CanSignInAsync(user))
            {
                return SignInResult.NotAllowed;
            }

            // CHECK EMAIL CONFIRMATION TỪ SETTINGS
            if (settings.SignInRequireConfirmedEmail && !await UserManager.IsEmailConfirmedAsync(user))
            {
                Logger.LogWarning("User cannot sign in without a confirmed email.");
                return SignInResult.NotAllowed;
            }

            // CHECK PHONE CONFIRMATION TỪ SETTINGS
            if (settings.SignInRequireConfirmedPhoneNumber && !await UserManager.IsPhoneNumberConfirmedAsync(user))
            {
                Logger.LogWarning("User cannot sign in without a confirmed phone number.");
                return SignInResult.NotAllowed;
            }

            // CHECK LOCKOUT
            if (await UserManager.IsLockedOutAsync(user))
            {
                return await LockedOut(user);
            }

            return null;
        }

        // Override PasswordSignInAsync
        public override async Task<SignInResult> PasswordSignInAsync(string userName, string password,
            bool isPersistent, bool lockoutOnFailure)
        {
            var user = await UserManager.FindByNameAsync(userName);
            if (user == null)
            {
                return SignInResult.Failed;
            }

            return await PasswordSignInAsync(user, password, isPersistent, lockoutOnFailure);
        }

        public override async Task<SignInResult> PasswordSignInAsync(User user, string password,
            bool isPersistent, bool lockoutOnFailure)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            // Check pre-signin (email confirmation, lockout, etc.)
            var attempt = await CheckPasswordSignInAsync(user, password, lockoutOnFailure);

            return attempt.Succeeded
                ? await SignInOrTwoFactorAsync(user, isPersistent)
                : attempt;
        }

        public override async Task<SignInResult> CheckPasswordSignInAsync(User user, string password, bool lockoutOnFailure)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            // ĐỌC SETTINGS TỪ DB
            var settings = await _settingsService.GetSettingsAsync();

            // Pre-check (email, phone, lockout)
            var error = await PreSignInCheck(user);
            if (error != null)
            {
                return error;
            }

            // Verify password
            if (await UserManager.CheckPasswordAsync(user, password))
            {
                var alwaysLockout = AppContext.TryGetSwitch("Microsoft.AspNetCore.Identity.CheckPasswordSignInAlwaysResetLockoutOnSuccess", out var enabled) && enabled;

                // Reset failed attempts on success
                if (alwaysLockout || await _dynamicUserManager.GetAccessFailedCountAsync(user) > 0)
                {
                    await ResetLockout(user);
                }

                return SignInResult.Success;
            }

            Logger.LogWarning("User failed to provide the correct password.");

            // Handle failed attempt với DYNAMIC LOCKOUT từ settings
            if (lockoutOnFailure && settings.LockoutAllowedForNewUsers)
            {
                // Increment failed count và check lockout
                await _dynamicUserManager.AccessFailedAsync(user);

                if (await UserManager.IsLockedOutAsync(user))
                {
                    return await LockedOut(user);
                }
            }

            return SignInResult.Failed;
        }
    }
}
