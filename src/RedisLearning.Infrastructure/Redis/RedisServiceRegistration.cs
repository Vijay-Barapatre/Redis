using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RedisLearning.Application.Interfaces;
using StackExchange.Redis;

namespace RedisLearning.Infrastructure.Redis;

/// <summary>
/// Redis service registration for dependency injection.
/// 
/// =============================================================================
/// CONNECTION MULTIPLEXER CONFIGURATION
/// =============================================================================
/// 
/// The ConnectionMultiplexer is the central object in StackExchange.Redis:
/// - Thread-safe and designed to be shared
/// - Expensive to create - create once and reuse
/// - Handles connection pooling internally
/// - Automatic reconnection on failure
/// 
/// CONFIGURATION OPTIONS EXPLAINED:
/// ---------------------------------
/// - EndPoints: Redis server endpoints (host:port)
/// - Password: Redis AUTH password (if required)
/// - DefaultDatabase: Which database to use (0-15)
/// - ConnectTimeout: How long to wait for connection
/// - SyncTimeout: Timeout for synchronous operations
/// - ConnectRetry: Number of connection retry attempts
/// - AbortOnConnectFail: If false, silently retry on startup failure
/// - Ssl: Enable TLS encryption (required for Azure Redis)
/// - AllowAdmin: Enable admin commands (FLUSHDB, CONFIG, etc.)
/// 
/// PRODUCTION BEST PRACTICES:
/// ---------------------------
/// 1. Use connection string from secure configuration
/// 2. Enable SSL for cloud Redis instances
/// 3. Set appropriate timeouts based on latency
/// 4. Configure retry policies
/// 5. Add health checks
/// </summary>
public static class RedisServiceRegistration
{
    /// <summary>
    /// Add Redis services to the DI container.
    /// </summary>
    public static IServiceCollection AddRedisServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Get Redis connection string from configuration
        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? "localhost:6379";  // Default for local development

        // Configure ConnectionMultiplexer options
        var options = ConfigurationOptions.Parse(redisConnectionString);
        
        // =====================================================================
        // CONNECTION SETTINGS
        // =====================================================================
        options.AbortOnConnectFail = false;     // Don't throw on startup if Redis unavailable
        options.ConnectRetry = 3;               // Retry connection 3 times
        options.ConnectTimeout = 5000;          // 5 second connection timeout
        options.SyncTimeout = 5000;             // 5 second operation timeout
        options.AsyncTimeout = 5000;            // 5 second async timeout
        options.ReconnectRetryPolicy = new ExponentialRetry(5000);  // Exponential backoff

        // =====================================================================
        // REGISTER CONNECTION MULTIPLEXER (Singleton)
        // =====================================================================
        // WHY SINGLETON:
        // - Connection is expensive to establish
        // - Designed to be shared across threads
        // - Internal connection pooling
        // - Automatic reconnection handling
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<IConnectionMultiplexer>>();
            
            try
            {
                var connection = ConnectionMultiplexer.Connect(options);
                
                // Log connection events for debugging
                connection.ConnectionFailed += (sender, args) =>
                {
                    logger.LogError(
                        "Redis connection failed: {Endpoint}, {FailureType}",
                        args.EndPoint, args.FailureType);
                };
                
                connection.ConnectionRestored += (sender, args) =>
                {
                    logger.LogInformation(
                        "Redis connection restored: {Endpoint}",
                        args.EndPoint);
                };
                
                connection.ErrorMessage += (sender, args) =>
                {
                    logger.LogWarning("Redis error: {Message}", args.Message);
                };

                logger.LogInformation(
                    "Redis connected successfully to: {Endpoints}",
                    string.Join(", ", connection.GetEndPoints().Select(e => e.ToString())));

                return connection;
            }
            catch (RedisConnectionException ex)
            {
                logger.LogError(ex, "Failed to connect to Redis. Caching will be unavailable.");
                throw;
            }
        });

        // =====================================================================
        // REGISTER CACHE SERVICES
        // =====================================================================
        // Scoped lifetime for cache services (new instance per request)
        // Underlying multiplexer is still singleton
        services.AddScoped<ICacheService, RedisCacheService>();
        
        // =====================================================================
        // REGISTER DATA STRUCTURE SERVICES (Phase 2)
        // =====================================================================
        services.AddScoped<IRedisStringOperations, DataStructures.RedisStringOperations>();
        services.AddScoped<IRedisHashOperations, DataStructures.RedisHashOperations>();
        services.AddScoped<IRedisListOperations, DataStructures.RedisListOperations>();
        services.AddScoped<IRedisSetOperations, DataStructures.RedisSetOperations>();
        services.AddScoped<IRedisSortedSetOperations, DataStructures.RedisSortedSetOperations>();

        return services;
    }

    /// <summary>
    /// Add Redis health check.
    /// 
    /// PRODUCTION TIP:
    /// Health checks are essential for:
    /// - Kubernetes liveness/readiness probes
    /// - Load balancer health monitoring
    /// - Automated alerting
    /// </summary>
    public static IHealthChecksBuilder AddRedisHealthCheck(
        this IHealthChecksBuilder builder,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Redis") ?? "localhost:6379";
        
        return builder.AddRedis(
            connectionString,
            name: "redis",
            tags: new[] { "cache", "redis" });
    }
}
