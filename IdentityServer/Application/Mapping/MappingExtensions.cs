using Application.Responses;
using Domain.Entities.AuditLog;
using Domain.Entities.Identity;

namespace Application.Mapping
{
    public static class MappingExtensions
    {
        public static UserResponse ToResponse(User user, List<string> roles)
        {
            return new UserResponse
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt,
                Roles = roles.ToArray()
            };
        }

        public static RoleResponse ToResponse(this Role role, int userCount)
        {
            return new RoleResponse
            {
                Id = role.Id,
                Name = role.Name!,
                Description = role.Description,
                Permissions = role.Permissions,
                IsSystemRole = role.IsSystemRole,
                CreatedAt = role.CreatedAt,
                UserCount = userCount
            };
        }

        public static AuditLogResponse ToResponse(this AuditLog log, string? userEmail = null)
        {
            Dictionary<string, string>? metadata = null;
            if (!string.IsNullOrEmpty(log.Metadata))
            {
                try
                {
                    metadata = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(log.Metadata);
                }
                catch { }
            }

            return new AuditLogResponse
            {
                Id = log.Id,
                UserId = log.UserId,
                UserEmail = userEmail,
                Action = log.Action,
                Resource = log.Resource,
                Details = log.Details,
                IpAddress = log.IpAddress,
                UserAgent = log.UserAgent,
                Severity = log.Severity,
                Timestamp = log.Timestamp,
                Metadata = metadata
            };
        }

        public static IdentityPagedResponse<T> ToPagedResponse<T>(
            this IQueryable<T> query,
            int pageNumber,
            int pageSize)
        {
            var totalCount = query.Count();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            var items = query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new IdentityPagedResponse<T>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = totalPages,
                TotalCount = totalCount
            };
        }
    }
}
