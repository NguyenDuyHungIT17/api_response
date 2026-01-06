using Domain.Entities.AuditLog;
using Domain.Entities.Bussiness;
using Domain.Entities.Identity;
using Domain.Entities.OpenIddict;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OpenIddict.EntityFrameworkCore.Models;

namespace Infrastructure.Data
{
    public class IdentityServerDbContext : IdentityDbContext<
    User, Role, int,
    UserClaim, UserRole, UserLogin,
    RoleClaim, UserToken>
    {
        public IdentityServerDbContext(DbContextOptions<IdentityServerDbContext> options) : base(options)
        {
        }

        // Custom entities
        public DbSet<UserSession> UserSessions { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<UserClaim> UserClaims { get; set; }
        public DbSet<UserLogin> UserLogins { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<UserToken> UserTokens { get; set; }
        public DbSet<RoleClaim> RoleClaims { get; set; }

        // OpenIddict entities (using custom entities)
        //public DbSet<CustomApplication> OpenIddictApplications { get; set; }
        //public DbSet<CustomAuthorization> OpenIddictAuthorizations { get; set; }
        //public DbSet<CustomScope> OpenIddictScopes { get; set; }
        //public DbSet<CustomToken> OpenIddictTokens { get; set; }
        public DbSet<TokenLifetimeSettings> TokenLifetimeSettings { get; set; }
        public DbSet<ClientIpRule> ClientIpRules { get; set; }
        public DbSet<IdentityPolicy> IdentityPolicies { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
           
            base.OnModelCreating(builder);

            builder.ApplyConfigurationsFromAssembly(typeof(IdentityServerDbContext).Assembly);

            //builder.Entity<OpenIddictEntityFrameworkCoreApplication>().ToTable("OpenIdApplications");
            //builder.Entity<OpenIddictEntityFrameworkCoreAuthorization>().ToTable("OpenIdAuthorizations");
            //builder.Entity<OpenIddictEntityFrameworkCoreScope>().ToTable("OpenIdScopes");
            //builder.Entity<OpenIddictEntityFrameworkCoreToken>().ToTable("OpenIdTokens");
        }
    }
}
