using Microsoft.AspNetCore.StaticFiles;
using SynonymsSearchTool.Api.Core;
using SynonymsSearchTool.Api.Infrastructure;
using SynonymsSearchTool.Api.Middleware;
using SynonymsSearchTool.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// OpenAPI is useful for local exploration of the contract; it is not registered in Production so schema/metadata is not exposed publicly.
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddOpenApi();

    // CORS is required only when the React dev server (Vite) calls the API from another origin. In Production the SPA is served
    // from the same host as the API (e.g. wwwroot), so cross-origin requests are unnecessary and CORS stays disabled.
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Frontend", policy =>
        {
            policy
                .WithOrigins(
                    "http://localhost:5173",
                    "http://localhost:5174",
                    "http://127.0.0.1:5173",
                    "http://127.0.0.1:5174")
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
    });
}

builder.Services.AddSingleton<ISynonymStore, InMemorySynonymStore>();
builder.Services.AddScoped<ISynonymService, SynonymService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors("Frontend");
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

// Default files must run before static files so "/" resolves to index.html before caching headers are applied to that document.
app.UseDefaultFiles();

var staticFileLoggerFactory = app.Services.GetRequiredService<ILoggerFactory>();
var staticFileEnv = app.Environment;
var staticFileOptions = new StaticFileOptions
{
    OnPrepareResponse = ctx =>
        StaticFileCacheHeaders.ApplyResponseHeaders(ctx, staticFileEnv, staticFileLoggerFactory)
};

app.UseStaticFiles(staticFileOptions);
app.MapControllers();

app.Run();

/// <summary>
/// Cache-Control rules for the Vite SPA in wwwroot: never cache the shell document, cache fingerprinted assets for a year.
/// </summary>
file static class StaticFileCacheHeaders
{
    private static readonly HashSet<string> LongCacheExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".js", ".css", ".png", ".jpg", ".jpeg", ".gif", ".svg", ".webp", ".ico", ".woff", ".woff2", ".ttf", ".eot", ".map"
    };

    public static void ApplyResponseHeaders(
        StaticFileResponseContext context,
        IHostEnvironment environment,
        ILoggerFactory loggerFactory)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        if (environment is null)
        {
            throw new ArgumentNullException(nameof(environment));
        }

        if (loggerFactory is null)
        {
            throw new ArgumentNullException(nameof(loggerFactory));
        }

        var httpContext = context.Context;
        var pathValue = httpContext.Request.Path.Value ?? string.Empty;
        var fileName = context.File?.Name ?? string.Empty;

        if (environment.IsDevelopment())
        {
            var log = loggerFactory.CreateLogger("StaticFiles");
            log.LogDebug("Serving static file: {Path}", pathValue);
        }

        // index.html is the SPA shell: it references hashed asset URLs. If the browser caches this file, users keep loading
        // old script/link tags after a deploy and see a broken or stale UI. Forcing revalidation ensures they always get the
        // latest shell, which points at the new /assets/* files.
        if (fileName.Equals("index.html", StringComparison.OrdinalIgnoreCase)
            || pathValue.EndsWith("/index.html", StringComparison.OrdinalIgnoreCase))
        {
            var headers = httpContext.Response.Headers;
            headers.CacheControl = "no-cache, no-store, must-revalidate";
            headers.Pragma = "no-cache";
            headers.Expires = "0";
            return;
        }

        // Vite emits hashed filenames under /assets/ (e.g. index-abc123.js). The hash changes on every content change, so a
        // long immutable cache is safe: updates ship under new URLs; only index.html must stay fresh.
        if (IsLongCacheStaticAsset(pathValue, fileName))
        {
            httpContext.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        }
    }

    private static bool IsLongCacheStaticAsset(string pathValue, string fileName)
    {
        if (string.IsNullOrEmpty(pathValue))
        {
            return false;
        }

        if (pathValue.Contains("/assets/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var ext = Path.GetExtension(fileName);
        return !string.IsNullOrEmpty(ext) && LongCacheExtensions.Contains(ext);
    }
}
