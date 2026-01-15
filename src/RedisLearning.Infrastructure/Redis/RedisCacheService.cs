using System.Text.Json;
using Microsoft.Extensions.Logging;
using RedisLearning.Application.Interfaces;
using StackExchange.Redis;

namespace RedisLearning.Infrastructure.Redis;

/// <summary>
/// Redis cache service implementation using StackExchange.Redis.
/// 
/// =============================================================================
/// PHASE 1: REDIS BASICS - CORE IMPLEMENTATION
/// =============================================================================
/// 
/// This class implements the fundamental Redis operations:
/// - SET: Store a value with optional expiration
/// - GET: Retrieve a value by key
/// - DEL: Delete a key
/// - EXISTS: Check if key exists
/// - EXPIRE: Set expiration on existing key
/// - TTL: Get remaining time to live
/// - MGET: Get multiple values
/// 
/// ARCHITECTURE NOTES:
/// --------------------
/// 1. Uses IConnectionMultiplexer (thread-safe, reusable connection)
/// 2. IDatabase is obtained per operation (lightweight operation)
/// 3. JSON serialization for complex objects
/// 4. Comprehensive logging for debugging
/// 5. Graceful error handling with fallback options
/// 
/// CONNECTION MULTIPLEXER BEST PRACTICES:
/// ---------------------------------------
/// - Create ONCE and reuse (expensive to create)
/// - Thread-safe - share across the application
/// - Handles reconnection automatically
/// - Configure via ConfigurationOptions for production
/// </summary>
public class RedisCacheService : ICacheService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _database;
    private readonly ILogger<RedisCacheService> _logger;

    // JSON serialization options for consistent behavior
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false  // Compact JSON saves memory in Redis
    };

    /// <summary>
    /// Initialize Redis cache service with connection multiplexer.
    /// 
    /// WHY INJECT IConnectionMultiplexer:
    /// -----------------------------------
    /// 1. Lifetime management by DI container
    /// 2. Single connection shared across services
    /// 3. Easy to mock for testing
    /// 4. Configuration managed externally
    /// </summary>
    public RedisCacheService(
        IConnectionMultiplexer redis,
        ILogger<RedisCacheService> logger)
    {
        _redis = redis ?? throw new ArgumentNullException(nameof(redis));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        // Get default database (index 0)
        // Redis supports 16 databases (0-15) by default
        _database = _redis.GetDatabase();
    }

    // ==========================================================================
    // SET OPERATION - Store value in Redis
    // ==========================================================================

    /// <inheritdoc />
    public async Task<bool> SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiry = null,
        CancellationToken cancellationToken = default)
    {
        // Validate inputs
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);

        try
        {
            // Serialize object to JSON
            // WHY JSON: 
            // - Human readable (debugging friendly)
            // - Language agnostic (other services can read)
            // - Supports complex nested objects
            var jsonValue = JsonSerializer.Serialize(value, _jsonOptions);

            // Execute SET command
            // StringSet is the .NET wrapper for Redis SET command
            // When expiry is provided, it uses SET key value EX seconds
            var result = await _database.StringSetAsync(
                key,
                jsonValue,
                expiry,
                When.Always,  // Always set (overwrite if exists)
                CommandFlags.None);

            _logger.LogDebug(
                "Cache SET: Key={Key}, Expiry={Expiry}, Success={Success}",
                key, expiry, result);

            return result;
        }
        catch (RedisConnectionException ex)
        {
            // Redis is unavailable - log and return false
            // Application should have fallback logic
            _logger.LogError(ex, "Redis connection failed for SET: {Key}", key);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in cache SET: {Key}", key);
            throw;
        }
    }

    // ==========================================================================
    // GET OPERATION - Retrieve value from Redis
    // ==========================================================================

    /// <inheritdoc />
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            // Execute GET command
            var value = await _database.StringGetAsync(key);

            // Check if key exists
            if (!value.HasValue)
            {
                _logger.LogDebug("Cache MISS: Key={Key}", key);
                return default;
            }

            _logger.LogDebug("Cache HIT: Key={Key}", key);

            // Deserialize JSON to object
            return JsonSerializer.Deserialize<T>(value!, _jsonOptions);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed for GET: {Key}", key);
            return default;  // Return null, let application fallback to DB
        }
        catch (JsonException ex)
        {
            // Corrupted or incompatible data in cache
            _logger.LogWarning(ex, "Failed to deserialize cached value: {Key}", key);
            
            // Delete corrupted key to prevent future errors
            await DeleteAsync(key, cancellationToken);
            return default;
        }
    }

    // ==========================================================================
    // DELETE OPERATION - Remove key from Redis
    // ==========================================================================

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            // Execute DEL command
            var result = await _database.KeyDeleteAsync(key);
            
            _logger.LogDebug("Cache DELETE: Key={Key}, Existed={Existed}", key, result);
            
            return result;
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed for DELETE: {Key}", key);
            return false;
        }
    }

    // ==========================================================================
    // EXISTS OPERATION - Check if key exists
    // ==========================================================================

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            // Execute EXISTS command
            return await _database.KeyExistsAsync(key);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed for EXISTS: {Key}", key);
            return false;
        }
    }

    // ==========================================================================
    // TTL OPERATIONS - Expiration management
    // ==========================================================================

    /// <inheritdoc />
    public async Task<bool> SetExpiryAsync(
        string key,
        TimeSpan expiry,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            // Execute EXPIRE command
            return await _database.KeyExpireAsync(key, expiry);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed for EXPIRE: {Key}", key);
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<TimeSpan?> GetTtlAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            // Execute TTL command
            var ttl = await _database.KeyTimeToLiveAsync(key);
            return ttl;
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed for TTL: {Key}", key);
            return null;
        }
    }

    // ==========================================================================
    // BATCH OPERATIONS - Multiple keys at once
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> DeleteManyAsync(
        IEnumerable<string> keys,
        CancellationToken cancellationToken = default)
    {
        var keyArray = keys.ToArray();
        if (keyArray.Length == 0) return 0;

        try
        {
            // Convert to RedisKey array
            var redisKeys = keyArray.Select(k => (RedisKey)k).ToArray();
            
            // Execute DEL with multiple keys
            var deleted = await _database.KeyDeleteAsync(redisKeys);
            
            _logger.LogDebug("Cache DELETE MANY: Count={Count}, Deleted={Deleted}", 
                keyArray.Length, deleted);
            
            return deleted;
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed for DELETE MANY");
            return 0;
        }
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, T?>> GetManyAsync<T>(
        IEnumerable<string> keys,
        CancellationToken cancellationToken = default)
    {
        var keyArray = keys.ToArray();
        var result = new Dictionary<string, T?>();
        
        if (keyArray.Length == 0) return result;

        try
        {
            // Convert to RedisKey array
            var redisKeys = keyArray.Select(k => (RedisKey)k).ToArray();
            
            // Execute MGET - single round trip for all keys
            var values = await _database.StringGetAsync(redisKeys);

            // Build result dictionary
            for (int i = 0; i < keyArray.Length; i++)
            {
                if (values[i].HasValue)
                {
                    try
                    {
                        result[keyArray[i]] = JsonSerializer.Deserialize<T>(values[i]!, _jsonOptions);
                    }
                    catch (JsonException)
                    {
                        result[keyArray[i]] = default;
                    }
                }
                else
                {
                    result[keyArray[i]] = default;
                }
            }

            _logger.LogDebug("Cache MGET: Requested={Requested}, Found={Found}",
                keyArray.Length, result.Count(kv => kv.Value != null));

            return result;
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed for MGET");
            return result;
        }
    }

    // ==========================================================================
    // CACHE-ASIDE PATTERN - The most common caching pattern
    // ==========================================================================

    /// <inheritdoc />
    public async Task<T?> GetOrSetAsync<T>(
        string key,
        Func<Task<T?>> factory,
        TimeSpan? expiry = null,
        CancellationToken cancellationToken = default)
    {
        // Step 1: Try to get from cache
        var cached = await GetAsync<T>(key, cancellationToken);
        if (cached != null)
        {
            return cached;  // Cache HIT - return cached value
        }

        // Step 2: Cache MISS - call factory to get fresh data
        _logger.LogDebug("Cache-Aside: Loading from source for Key={Key}", key);
        
        var value = await factory();
        if (value == null)
        {
            return default;
        }

        // Step 3: Store in cache for future requests
        await SetAsync(key, value, expiry, cancellationToken);

        return value;
    }
}
