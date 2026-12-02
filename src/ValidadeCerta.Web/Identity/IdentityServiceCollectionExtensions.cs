using Microsoft.AspNetCore.Identity;
using ValidadeCerta.Infrastructure.Identity;
using ValidadeCerta.Infrastructure.Persistence;

namespace ValidadeCerta.Web.Identity;

public static class IdentityServiceCollectionExtensions
{
    public const string StoreOwnerPolicy = "StoreOwner";
    public const string AdminPolicy = "Admin";

    public static IServiceCollection AddWebIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCascadingAuthenticationState();
        services.AddScoped<IdentityRedirectManager>();
        services.AddScoped<AccountService>();
        services.AddScoped<AccountEmailService>();
        services.AddMemoryCache();
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(24));
        services.AddSingleton(TimeProvider.System);

        var authentication = services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = IdentityConstants.ApplicationScheme;
                options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
            });

        var googleClientId = configuration["Authentication:Google:ClientId"];
        var googleClientSecret = configuration["Authentication:Google:ClientSecret"];
        if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
        {
            authentication.AddGoogle(options =>
            {
                options.ClientId = googleClientId;
                options.ClientSecret = googleClientSecret;
                options.CallbackPath = "/conta/google-retorno";
                options.Events.OnRemoteFailure = context =>
                {
                    context.HttpContext.RequestServices
                        .GetRequiredService<ILoggerFactory>()
                        .CreateLogger("ExternalLogin")
                        .LogWarning(context.Failure, "Falha no login com Google.");

                    context.Response.Redirect("/entrar?erro=login-externo");
                    context.HandleResponse();
                    return Task.CompletedTask;
                };
            });
        }

        authentication.AddIdentityCookies();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/entrar";
            options.LogoutPath = "/conta/sair";
            options.AccessDeniedPath = "/acesso-negado";
        });

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedAccount = false;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<PortugueseIdentityErrorDescriber>();

        services.AddAuthorizationBuilder()
            .AddPolicy(StoreOwnerPolicy, policy => policy.RequireRole(Roles.StoreOwner))
            .AddPolicy(AdminPolicy, policy => policy.RequireRole(Roles.Admin));

        return services;
    }
}
