using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;


namespace IdentityServer.Configurations
{
    public static class DatabaseConfiguration
    {
        public static IServiceCollection AddDatabaseConfiguration(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddDbContext<IdentityServerDbContext>(options =>
            {
                var connectionString = configuration.GetConnectionString("SQLConnection");

                options.UseSqlServer(connectionString, sqlOptions =>
                {
                    // Retry on transient failures
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);

                    // Command timeout
                    sqlOptions.CommandTimeout(30);
                });

                // Register OpenIddict entities
                options.UseOpenIddict();

                // Enable sensitive data logging in development
                if (configuration.GetValue<bool>("Logging:EnableSensitiveDataLogging"))
                {
                    options.EnableSensitiveDataLogging();
                }
            });

            return services;
        }
    }
}
