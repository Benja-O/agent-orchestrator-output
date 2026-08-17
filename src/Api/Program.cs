using Api.Endpoints;
using Api.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// OpenAPI: required so the orchestrator can verify the endpoints exist
builder.Services.AddOpenApi();

// EF Core InMemory persistence
builder.Services.AddDbContext<TareasDbContext>(options =>
    options.UseInMemoryDatabase("GestorTareas"));

// Repository for task operations
builder.Services.AddScoped<TareasRepository>();

// CORS: allow requests from the frontend in Development
// The frontend runs in its own process at a different port, so all requests are cross-origin
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(corsBuilder =>
        {
            corsBuilder
                .AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        });
    });
}

var app = builder.Build();

// Enable CORS in Development
if (app.Environment.IsDevelopment())
{
    app.UseCors();
}

// OpenAPI endpoint
app.MapOpenApi();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<TareasDbContext>();
    dbContext.Database.EnsureCreated();
}

// Map endpoints
app.MapTareasEndpoints();

app.Run();
