using Egov.DBIP.Application.DTOs.Request;
using Egov.DBIP.Application.DTOs.Response;
using Egov.DBIP.Application.Interfaces;
using Egov.DBIP.Application.Mapping;
using Egov.DBIP.Domain.Entities.Category;
using Egov.DBIP.Infrastructure.Repositories.Interface;
using Egov.DBIP.Infrastructure.UnitOfWork;
using Egov.DBIP.Shared.Responses;
using Microsoft.Extensions.Logging;

namespace Egov.DBIP.Application.Services
{
    public class LevelDepartmentService : ILevelDepartmentService
    {
        private readonly ILogger<LevelDepartmentService> _logger;
        public LevelDepartmentService(ILogger<LevelDepartmentService> logger)
        {
            _logger = logger;
        }

       
    }
}
