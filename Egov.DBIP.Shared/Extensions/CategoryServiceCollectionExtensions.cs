using Egov.DBIP.Infrastructure.Database;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Egov.DBIP.Shared.Extensions
{
    public static class CategoryServiceCollectionExtensions
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {

            var connectionString = configuration.GetConnectionString("DefaultConnection");

            services.AddScoped<AdoHelper>(_ => new AdoHelper(connectionString));

            return services;
        }
    }
}
