
using Egov.DBIP.Application.Interfaces;
using Egov.DBIP.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Egov.DBIP.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<IDepartmentService, DepartmentService>();
            services.AddScoped<ILevelDepartmentService, LevelDepartmentService>();
            services.AddScoped<ITreeDepartmentService, TreeDepartmentService>();
            return services;
        }
    }

}
