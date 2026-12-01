using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using ValidadeCerta.Infrastructure.Identity;
using ValidadeCerta.Web.Components.Account.Pages;

namespace ValidadeCerta.Web.Identity;

public static class IdentityEndpoints
{
    public static IEndpointConventionBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var account = endpoints.MapGroup("/conta");

        account.MapPost("/login-externo", (
            HttpContext context,
            [FromServices] SignInManager<ApplicationUser> signInManager,
            [FromForm] string provider,
            [FromForm] string? returnUrl) =>
        {
            IEnumerable<KeyValuePair<string, StringValues>> query =
            [
                new("ReturnUrl", returnUrl ?? "/"),
                new("Action", ExternalLogin.LoginCallbackAction),
            ];

            var redirectUrl = UriHelper.BuildRelative(context.Request.PathBase, ExternalLogin.Route, QueryString.Create(query));
            var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return TypedResults.Challenge(properties, [provider]);
        });

        account.MapPost("/sair", async (
            [FromServices] SignInManager<ApplicationUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return TypedResults.LocalRedirect("~/");
        });

        return account;
    }
}
