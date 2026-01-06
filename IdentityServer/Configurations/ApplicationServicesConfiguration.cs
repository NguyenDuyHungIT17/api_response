using Application.interfaces;
using Application.Interfaces;
using IdentityServer.Application.Interfaces;
using IdentityServer.Infrastructure.Services;
using Infrastructure.Services;

namespace IdentityServer.Configurations
{
    public static class ApplicationServicesConfiguration
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddMemoryCache();
            services.AddDistributedMemoryCache();

            services.AddScoped<IAuditService, AuditService>();
            services.AddScoped<IClientManager, ClientManager>();
            services.AddScoped<ISessionService, SessionService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IMfaTokenService, MfaTokenService>();
            
            services.AddScoped<IIdentityPolicyService, IdentityPolicyService>();
            services.AddHttpContextAccessor();

            return services;
        }
    }
}
