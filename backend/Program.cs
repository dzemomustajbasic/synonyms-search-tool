using SynonymsSearchTool.Api.Core;
using SynonymsSearchTool.Api.Infrastructure;
using SynonymsSearchTool.Api.Middleware;
using SynonymsSearchTool.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Application services
builder.Services.AddSingleton<ISynonymStore, InMemorySynonymStore>();
builder.Services.AddScoped<ISynonymService, SynonymService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("Frontend");
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

app.Run();
