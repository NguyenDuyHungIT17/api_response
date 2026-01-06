using IdentityServer.Configurations;
using Microsoft.AspNetCore.Authentication.Cookies;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Database
builder.Services.AddDatabaseConfiguration(builder.Configuration);

// Application Services
builder.Services.AddApplicationServices();

// Identity
builder.Services.AddIdentityConfiguration();

// OpenIddict
builder.Services.AddOpenIddictConfiguration(builder.Environment);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme);
builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Add Swagger for API documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHostedService<DatabaseSeeder>();

var app = builder.Build();

// Seed clients ngay khi start
using (var scope = app.Services.CreateScope())
{
    var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
    
    // Xóa client cũ nếu có
    var existingClient = await manager.FindByClientIdAsync("postman");
    if (existingClient != null)
    {
        await manager.DeleteAsync(existingClient);
    }
    
    // Tạo mới
    await manager.CreateAsync(new OpenIddictApplicationDescriptor
    {
        ClientId = "postman",
        ClientSecret = "postman-secret",
        DisplayName = "Postman Client",
        ClientType = ClientTypes.Confidential,
        Permissions =
        {
            Permissions.GrantTypes.Password,
            Permissions.GrantTypes.RefreshToken,
            Permissions.Endpoints.Token,
            Permissions.Scopes.Email,
            Permissions.Scopes.Profile,
            Permissions.Scopes.Roles,
            Permissions.Prefixes.Scope + "offline_access",
            Permissions.Prefixes.Scope + "api"
        }
    });
    
    Console.WriteLine("✅ Client 'postman' created successfully!");
}

// Middleware pipeline
app.ConfigureMiddleware(builder.Environment);

app.Run();
