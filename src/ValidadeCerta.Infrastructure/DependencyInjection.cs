using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ValidadeCerta.Application.Email;
using ValidadeCerta.Application.Images;
using ValidadeCerta.Infrastructure.Email;
using ValidadeCerta.Infrastructure.Images;
using ValidadeCerta.Infrastructure.Persistence;

namespace ValidadeCerta.Infrastructure;

public static class DependencyInjection
{
    public const string LocalStorage = "Local";
    public const string S3Storage = "S3";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Connection string 'Default' não configurada. Defina a variável ConnectionStrings__Default.");

        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite().EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention());

        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();

        var provider = StorageProvider(configuration);
        if (provider == S3Storage)
        {
            services.Configure<S3ImageStorageOptions>(configuration.GetSection("Storage:S3"));
            services.AddSingleton<IImageStorage, S3ImageStorage>();
        }
        else
        {
            services.Configure<LocalImageStorageOptions>(configuration.GetSection("Storage:Local"));
            services.AddSingleton<IImageStorage, LocalImageStorage>();
        }

        var emailSection = configuration.GetSection("Email");
        services.Configure<EmailOptions>(emailSection);
        if (emailSection.Get<EmailOptions>() is { IsSmtpConfigured: true })
            services.AddSingleton<IEmailService, SmtpEmailService>();
        else
            services.AddSingleton<IEmailService, LogEmailService>();

        return services;
    }

    public static string StorageProvider(IConfiguration configuration)
        => string.Equals(configuration["Storage:Provider"], S3Storage, StringComparison.OrdinalIgnoreCase) ? S3Storage : LocalStorage;

    public static async Task ApplyMigrationsAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
