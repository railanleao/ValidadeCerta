using System.IO.Compression;
using Microsoft.AspNetCore.ResponseCompression;
using ValidadeCerta.Infrastructure;
using ValidadeCerta.Web.Common;
using ValidadeCerta.Web.Components;
using ValidadeCerta.Web.Identity;
using ValidadeCerta.Web.Products;
using ValidadeCerta.Web.Reservations;
using ValidadeCerta.Web.Seo;
using ValidadeCerta.Web.Showcase;
using ValidadeCerta.Web.Stores;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHosting(builder.Configuration, builder.Environment);

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);

builder.Services.AddWebIdentity(builder.Configuration);
builder.Services.AddSingleton<BusinessClock>();
builder.Services.Configure<LegalOptions>(builder.Configuration.GetSection("Legal"));
builder.Services.AddScoped<StoreService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<ShowcaseService>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddSingleton(SiteUrl.From(builder.Configuration));
builder.Services.AddHostedService<ReservationMaintenanceService>();

var app = builder.Build();

await app.PrepareDatabaseAsync();
await app.Services.SeedIdentityAsync(app.Configuration);

app.UseProxyHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseResponseCompression();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseLocalUploads();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapHealth();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapIdentityEndpoints();
app.MapCheckInEndpoints();
app.MapSeoEndpoints();

await app.RunAsync();
