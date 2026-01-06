using Infrastructure.Data;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace IdentityServer.Configurations
{
    public static class OpenIddictConfiguration
    {
        public static IServiceCollection AddOpenIddictConfiguration(
            this IServiceCollection services,
            IWebHostEnvironment environment)
        {
            services.AddOpenIddict()
                .AddCore(options =>
                {
                    options.UseEntityFrameworkCore()
                           .UseDbContext<IdentityServerDbContext>();
                })
                .AddServer(options =>
                {
                    // Endpoints - KHÔNG cần Uri object trong v5/v6/v7
                    options.SetTokenEndpointUris("connect/token") // Bỏ leading slash
                           .SetUserInfoEndpointUris("connect/userinfo")
                           .SetRevocationEndpointUris("connect/revoke")
                           .SetIntrospectionEndpointUris("/connect/introspect")
                           .SetAuthorizationEndpointUris("/connect/authorize");

                    // Flows
                    options.AllowPasswordFlow()
                           .AllowRefreshTokenFlow()
                           .AllowClientCredentialsFlow()
                           .AllowCustomFlow("urn:openid:params:grant-type:mfa");

                    // Keys
                    if (environment.IsDevelopment())
                    {
                        options.AddEphemeralEncryptionKey()
                               .AddEphemeralSigningKey();
                        options.DisableAccessTokenEncryption(); // v5+
                    }

                    // Token lifetimes
                    options.SetAccessTokenLifetime(TimeSpan.FromMinutes(30));
                    options.SetRefreshTokenLifetime(TimeSpan.FromDays(14));

                    // Scopes
                    options.RegisterScopes(Scopes.OpenId, Scopes.Email, Scopes.Profile,
                                          Scopes.Roles, Scopes.OfflineAccess, "api");

                    // ASP.NET Core
                    options.UseAspNetCore()
                           .EnableTokenEndpointPassthrough()
                           .EnableUserInfoEndpointPassthrough();
                })
                .AddValidation(options =>
                {
                    options.UseLocalServer();
                    options.UseAspNetCore();
                });

            return services;
        }
    }
}
