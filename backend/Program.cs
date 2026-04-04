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
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

app.Run();
