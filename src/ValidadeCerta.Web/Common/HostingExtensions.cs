using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using ValidadeCerta.Infrastructure;
using ValidadeCerta.Infrastructure.Images;
using ValidadeCerta.Infrastructure.Persistence;

namespace ValidadeCerta.Web.Common;

public static class HostingExtensions
{
    public static IServiceCollection AddHosting(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        services.AddDataProtection()
            .SetApplicationName("ValidadeCerta")
            .PersistKeysToDbContext<AppDbContext>();

        services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: [DatabaseHealthCheck.Tag]);

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        services.PostConfigure<LocalImageStorageOptions>(options =>
        {
            if (string.IsNullOrWhiteSpace(options.RootPath))
                options.RootPath = Path.Combine(environment.ContentRootPath, "App_Data", "uploads");
        });

        return services;
    }

    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
            await app.Services.ApplyMigrationsAsync();
    }

    public static WebApplication UseProxyHeaders(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            app.UseForwardedHeaders();

        return app;
    }

    public static WebApplication UseLocalUploads(this WebApplication app)
    {
        if (DependencyInjection.StorageProvider(app.Configuration) != DependencyInjection.LocalStorage)
            return app;

        var storage = app.Services.GetRequiredService<IOptions<LocalImageStorageOptions>>().Value;
        Directory.CreateDirectory(storage.RootPath);
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(Path.GetFullPath(storage.RootPath)),
            RequestPath = storage.PublicPath,
            OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable",
        });

        return app;
    }

    public static WebApplication MapHealth(this WebApplication app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/db", new HealthCheckOptions { Predicate = check => check.Tags.Contains(DatabaseHealthCheck.Tag) });
        return app;
    }
}
