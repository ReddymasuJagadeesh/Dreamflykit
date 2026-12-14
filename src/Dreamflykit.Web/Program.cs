using System.Threading.RateLimiting;
using Dreamflykit.Infrastructure.DependencyInjection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args); 
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// ------------------------------------------------------------
// Infrastructure (Database, Identity, Auth Cookies & Services)
// ------------------------------------------------------------

builder.Services.AddInfrastructure(
    builder.Configuration,
    builder.Environment);

// ------------------------------------------------------------
// Web Presentation Coordinators & Security Filters
// ------------------------------------------------------------

builder.Services.AddScoped<Dreamflykit.Web.Services.ICategoryHubCoordinator, Dreamflykit.Web.Services.CategoryHubCoordinator>();
builder.Services.AddScoped<Dreamflykit.Web.Areas.Admin.Filters.AdminMfaFilter>();

// ------------------------------------------------------------
// Rate Limiting (OWASP ASVS 3.2.1 / 3.2.2)
// ------------------------------------------------------------

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.Headers.Append("Retry-After", "60");
        context.HttpContext.Response.ContentType = "text/plain";
        await context.HttpContext.Response.WriteAsync("Too many requests. Please slow down and try again later.", cancellationToken: token);
    };

    options.AddPolicy("auth-policy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown_auth",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("checkout-policy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.User.Identity?.Name ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown_checkout",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromSeconds(30),
                QueueLimit = 0
            }));
});

// ------------------------------------------------------------
// MVC
// ------------------------------------------------------------

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddHealthChecks()
    .AddCheck<Dreamflykit.Web.Health.DatabaseHealthCheck>("database", tags: new[] { "ready", "db" });

var app = builder.Build();

// ------------------------------------------------------------
// Database Migration & Seeding (delegated to Infrastructure)
// ------------------------------------------------------------

await app.Services.InitializeDreamflykitDatabaseAsync(app.Environment.WebRootPath);

// ------------------------------------------------------------
// HTTP request pipeline & Security Headers
// ------------------------------------------------------------

app.UseForwardedHeaders();

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "SAMEORIGIN");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Permissions-Policy", "geolocation=(), microphone=(), camera=()");
    context.Response.Headers.Append("Content-Security-Policy", 
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline' 'unsafe-eval' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com https://sdk.cashfree.com; " +
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://cdn.jsdelivr.net; " +
        "font-src 'self' data: https://fonts.gstatic.com; " +
        "img-src 'self' data: https: blob:; " +
        "connect-src 'self' https://sandbox.cashfree.com https://api.cashfree.com; " +
        "frame-src 'self' https://sdk.cashfree.com; " +
        "base-uri 'self'; " +
        "form-action 'self' https://sandbox.cashfree.com https://api.cashfree.com;");

    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Sanitize malformed consecutive slashes and duplicated study-essentials route paths
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value;
    if (!string.IsNullOrEmpty(path))
    {
        if (path.Contains("//") || path.Contains("/category/study-essentials/category/study-essentials/"))
        {
            var cleanPath = path;
            while (cleanPath.Contains("//"))
            {
                cleanPath = cleanPath.Replace("//", "/");
            }
            if (cleanPath.Contains("/category/study-essentials/category/study-essentials/"))
            {
                cleanPath = cleanPath.Replace("/category/study-essentials/category/study-essentials/", "/category/study-essentials/");
            }
            context.Response.Redirect(cleanPath + context.Request.QueryString, permanent: true);
            return;
        }
    }
    await next();
});

app.UseStaticFiles();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

// Observability & Orchestrator Probes
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapHealthChecks("/health");

// ------------------------------------------------------------
// Area routes
// ------------------------------------------------------------

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

// ------------------------------------------------------------
// Default route
// ------------------------------------------------------------

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();