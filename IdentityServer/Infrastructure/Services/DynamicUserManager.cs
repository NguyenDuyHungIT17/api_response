using Application.Interfaces;
using Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace IdentityServer.Infrastructure.Services
{
    public class DynamicUserManager : UserManager<User>
    {
        private readonly IIdentityPolicyService _settingsService;

        public DynamicUserManager(
            IUserStore<User> store,
            IOptions<IdentityOptions> optionsAccessor,
            IPasswordHasher<User> passwordHasher,
            IEnumerable<IUserValidator<User>> userValidators,
            IEnumerable<IPasswordValidator<User>> passwordValidators,
            ILookupNormalizer keyNormalizer,
            IdentityErrorDescriber errors,
            IServiceProvider services,
            ILogger<UserManager<User>> logger,
            IIdentityPolicyService settingsService)
            : base(store, optionsAccessor, passwordHasher, userValidators, passwordValidators,
                   keyNormalizer, errors, services, logger)
        {
            _settingsService = settingsService;
        }

        // Override để check RequireUniqueEmail từ DB
        public override async Task<IdentityResult> CreateAsync(User user)
        {
            var settings = await _settingsService.GetSettingsAsync();

            if (settings.UserRequireUniqueEmail)
            {
                var existingUser = await FindByEmailAsync(user.Email);
                if (existingUser != null)
                {
                    return IdentityResult.Failed(new IdentityError
                    {
                        Code = "DuplicateEmail",
                        Description = $"Email '{user.Email}' is already taken."
                    });
                }
            }

            return await base.CreateAsync(user);
        }

        // Override AccessFailedAsync để áp dụng lockout settings động
        public override async Task<IdentityResult> AccessFailedAsync(User user)
        {
            ThrowIfDisposed();
            var store = GetUserLockoutStore();

            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            // ĐỌC SETTINGS TỪ DB
            var settings = await _settingsService.GetSettingsAsync();

            // Tăng failed count
            var count = await store.IncrementAccessFailedCountAsync(user, CancellationToken);

            // ÁP DỤNG LOCKOUT NẾU VƯỢT QUÁ ATTEMPTS TỪ SETTINGS
            if (count >= settings.LockoutMaxFailedAccessAttempts)
            {
                var lockoutEnd = DateTimeOffset.UtcNow.Add(TimeSpan.FromMinutes(settings.LockoutDefaultLockoutMinutes));
                await store.SetLockoutEndDateAsync(user, lockoutEnd, CancellationToken);
            }

            return await UpdateAsync(user);
        }

        private IUserLockoutStore<User> GetUserLockoutStore()
        {
            var cast = Store as IUserLockoutStore<User>;
            if (cast == null)
            {
                throw new NotSupportedException("Store does not implement IUserLockoutStore");
            }
            return cast;
        }
    }
}
