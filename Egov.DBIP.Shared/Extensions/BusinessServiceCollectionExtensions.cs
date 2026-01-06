using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Egov.DBIP.Infrastructure.Data;
using Egov.DBIP.Infrastructure.UnitOfWork;
using Egov.DBIP.Infrastructure.Repositories.Implements;
using Egov.DBIP.Infrastructure.Repositories.Interface;

namespace Egov.DBIP.Shared.Extensions
{
    public static class BusinessServiceCollectionExtensions
    {
        public static IServiceCollection AddMyAppCore(this IServiceCollection services, IConfiguration config)
        {
            services.AddDbContext<BusinessContext>(opt =>
            opt.UseSqlServer(config.GetConnectionString("SQLConnection")));


            services.AddScoped<IBusinessUnitOfWork, BusinessUnitOfWork>();
            services.AddScoped(typeof(IBusinessRepository<>), typeof(BusinessRepository<>));

            return services;
        }
    }
}
