using System.IO.Compression;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using ValidadeCerta.Infrastructure;
using ValidadeCerta.Infrastructure.Images;
using ValidadeCerta.Web.Common;
using ValidadeCerta.Web.Components;
using ValidadeCerta.Web.Identity;
using ValidadeCerta.Web.Products;
using ValidadeCerta.Web.Showcase;
using ValidadeCerta.Web.Stores;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.PostConfigure<LocalImageStorageOptions>(options =>
{
    if (string.IsNullOrWhiteSpace(options.RootPath))
        options.RootPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "uploads");
});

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
builder.Services.AddScoped<StoreService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<ShowcaseService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.Services.ApplyMigrationsAsync();
}

await app.Services.SeedIdentityAsync(app.Configuration);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseResponseCompression();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

var storage = app.Services.GetRequiredService<IOptions<LocalImageStorageOptions>>().Value;
Directory.CreateDirectory(storage.RootPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Path.GetFullPath(storage.RootPath)),
    RequestPath = storage.PublicPath,
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable",
});

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapIdentityEndpoints();

await app.RunAsync();
