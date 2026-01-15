using RedisLearning.Infrastructure.Redis;

// =============================================================================
// Redis + MongoDB Learning Project - API Configuration
// =============================================================================
// This is the entry point for the Web API demonstrating Redis caching patterns.
// 
// STARTUP SEQUENCE:
// 1. Configure services (DI container)
// 2. Add Redis connection and services
// 3. Add health checks
// 4. Configure middleware pipeline
// 5. Map endpoints
// =============================================================================

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
// SERVICES CONFIGURATION
// =============================================================================

// Add controllers with JSON options
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.WriteIndented = true;
    });

// Add API explorer and Swagger for documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Redis Learning API",
        Version = "v1",
        Description = "API for learning Redis caching patterns with .NET 8",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Redis Learning Project",
            Email = "learn@redis.dev"
        }
    });
});

// =============================================================================
// REDIS SERVICES
// =============================================================================
// Add Redis connection multiplexer and cache services
// Configuration is loaded from appsettings.json
builder.Services.AddRedisServices(builder.Configuration);

// =============================================================================
// HEALTH CHECKS
// =============================================================================
// Health checks are essential for:
// - Kubernetes liveness/readiness probes
// - Load balancer health monitoring
// - Automated alerting systems
builder.Services.AddHealthChecks()
    .AddRedisHealthCheck(builder.Configuration);

// =============================================================================
// BUILD APPLICATION
// =============================================================================
var app = builder.Build();

// =============================================================================
// MIDDLEWARE PIPELINE
// =============================================================================

// Development: Enable Swagger UI
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Redis Learning API v1");
        options.RoutePrefix = string.Empty;  // Swagger at root URL
    });
}

// HTTPS redirection
app.UseHttpsRedirection();

// Authorization middleware (placeholder for future auth)
app.UseAuthorization();

// =============================================================================
// ENDPOINTS
// =============================================================================

// Map controller endpoints
app.MapControllers();

// Map health check endpoint
app.MapHealthChecks("/health");

// =============================================================================
// RUN APPLICATION
// =============================================================================
app.Run();
