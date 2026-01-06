using Egov.DBIP.Application.DTOs.Response;
using Egov.DBIP.Application.Interfaces;
using Egov.DBIP.Domain.Entities.Category;
using Egov.DBIP.Infrastructure.UnitOfWork;
using Egov.DBIP.Shared.Responses;
using Microsoft.Extensions.Logging;

namespace Egov.DBIP.Application.Services
{
    public class TreeDepartmentService : ITreeDepartmentService
    {
        private readonly ILogger<TreeDepartmentService> _logger;

        public TreeDepartmentService(ILogger<TreeDepartmentService> logger)
        {
            _logger = logger;
        }

        
    }
}
