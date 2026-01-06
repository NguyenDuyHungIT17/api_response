using IdentityServer.Middleware;

namespace IdentityServer.Configurations
{
    public static class MiddlewareConfiguration
    {
        public static WebApplication ConfigureMiddleware(
        this WebApplication app,
        IWebHostEnvironment environment)
        {
            // Exception handling
            if (environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            // HTTPS redirection
            app.UseHttpsRedirection();

            // Static files
            app.UseStaticFiles();

            // Routing
            app.UseRouting();

            app.UseMiddleware<IpWhitelistMiddleware>();
            app.UseMiddleware<ForcePasswordChangeMiddleware>();

            // Authentication & Authorization
            app.UseAuthentication();
            app.UseAuthorization();

            // Endpoints
            app.MapControllers();
            app.MapDefaultControllerRoute();

            return app;
        }
    }
}
