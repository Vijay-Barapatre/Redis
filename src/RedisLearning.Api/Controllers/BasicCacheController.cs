using Microsoft.AspNetCore.Mvc;
using RedisLearning.Application.Interfaces;
using RedisLearning.Domain.Entities;
using RedisLearning.Shared.Constants;

namespace RedisLearning.Api.Controllers;

/// <summary>
/// Controller for demonstrating basic Redis cache operations.
/// 
/// =============================================================================
/// PHASE 1: REDIS BASICS - API ENDPOINTS
/// =============================================================================
/// 
/// This controller demonstrates:
/// 1. SET - Store value in cache
/// 2. GET - Retrieve value from cache
/// 3. DELETE - Remove value from cache
/// 4. TTL - Check time to live
/// 5. EXPIRE - Set expiration
/// 
/// Each endpoint includes detailed explanations for learning purposes.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class BasicCacheController : ControllerBase
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<BasicCacheController> _logger;

    public BasicCacheController(
        ICacheService cacheService,
        ILogger<BasicCacheController> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    // ==========================================================================
    // STRING OPERATIONS - Basic SET/GET
    // ==========================================================================

    /// <summary>
    /// Store a simple string value in cache.
    /// 
    /// Redis Command: SET key value [EX seconds]
    /// 
    /// LEARNING POINTS:
    /// - This is the most basic Redis operation
    /// - Optional TTL prevents stale data
    /// - Without TTL, data lives until evicted or deleted
    /// </summary>
    /// <param name="key">The cache key</param>
    /// <param name="value">The string value to store</param>
    /// <param name="ttlSeconds">Optional: Time to live in seconds</param>
    [HttpPost("string/set")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> SetString(
        [FromQuery] string key,
        [FromQuery] string value,
        [FromQuery] int? ttlSeconds = null)
    {
        // Validate inputs
        if (string.IsNullOrWhiteSpace(key))
            return BadRequest("Key is required");

        if (string.IsNullOrWhiteSpace(value))
            return BadRequest("Value is required");

        // Determine expiry
        TimeSpan? expiry = ttlSeconds.HasValue
            ? TimeSpan.FromSeconds(ttlSeconds.Value)
            : null;

        // Execute SET
        var success = await _cacheService.SetAsync(key, value, expiry);

        return Ok(new
        {
            Success = success,
            Key = key,
            Value = value,
            Expiry = expiry?.ToString() ?? "No expiration",
            RedisCommand = ttlSeconds.HasValue
                ? $"SET {key} \"{value}\" EX {ttlSeconds}"
                : $"SET {key} \"{value}\""
        });
    }

    /// <summary>
    /// Retrieve a string value from cache.
    /// 
    /// Redis Command: GET key
    /// 
    /// LEARNING POINTS:
    /// - Returns null if key doesn't exist
    /// - This is a cache miss - should trigger DB lookup in real apps
    /// </summary>
    /// <param name="key">The cache key to retrieve</param>
    [HttpGet("string/get/{key}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetString(string key)
    {
        var value = await _cacheService.GetAsync<string>(key);

        if (value == null)
        {
            return NotFound(new
            {
                Key = key,
                Status = "CACHE MISS",
                RedisCommand = $"GET {key}",
                Explanation = "Key not found. In real apps, this triggers a database lookup."
            });
        }

        return Ok(new
        {
            Key = key,
            Value = value,
            Status = "CACHE HIT",
            RedisCommand = $"GET {key}"
        });
    }

    // ==========================================================================
    // JSON OBJECT OPERATIONS - Complex types
    // ==========================================================================

    /// <summary>
    /// Store a User object in cache.
    /// 
    /// Redis Command: SET key serialized_json [EX seconds]
    /// 
    /// LEARNING POINTS:
    /// - Complex objects are JSON serialized
    /// - Uses centralized cache key strategy
    /// - TTL prevents stale user data
    /// </summary>
    [HttpPost("user")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> SetUser([FromBody] User user)
    {
        if (user == null || user.Id <= 0)
            return BadRequest("Valid user with ID is required");

        // Use centralized cache key
        var key = CacheKeys.User(user.Id);

        // Store with 15-minute TTL (configurable)
        var expiry = CacheDurations.Medium;
        var success = await _cacheService.SetAsync(key, user, expiry);

        return Ok(new
        {
            Success = success,
            CacheKey = key,
            User = user,
            Expiry = expiry.ToString(),
            Explanation = "User object serialized to JSON and stored in Redis"
        });
    }

    /// <summary>
    /// Retrieve a User object from cache.
    /// 
    /// Redis Command: GET redis-learn:user:{id}
    /// 
    /// LEARNING POINTS:
    /// - Automatic JSON deserialization
    /// - Demonstrates strongly-typed cache retrieval
    /// </summary>
    [HttpGet("user/{id:int}")]
    [ProducesResponseType(typeof(User), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetUser(int id)
    {
        var key = CacheKeys.User(id);
        var user = await _cacheService.GetAsync<User>(key);

        if (user == null)
        {
            return NotFound(new
            {
                CacheKey = key,
                Status = "CACHE MISS",
                Explanation = "User not in cache. Normally, you'd load from database here."
            });
        }

        return Ok(new
        {
            CacheKey = key,
            Status = "CACHE HIT",
            User = user
        });
    }

    // ==========================================================================
    // DELETE OPERATIONS - Cache invalidation
    // ==========================================================================

    /// <summary>
    /// Delete a key from cache.
    /// 
    /// Redis Command: DEL key
    /// 
    /// LEARNING POINTS:
    /// - Used for explicit cache invalidation
    /// - Essential when data is updated in database
    /// - Part of cache busting pattern
    /// </summary>
    [HttpDelete("{key}")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> Delete(string key)
    {
        var existed = await _cacheService.ExistsAsync(key);
        var deleted = await _cacheService.DeleteAsync(key);

        return Ok(new
        {
            Key = key,
            ExistedBefore = existed,
            Deleted = deleted,
            RedisCommand = $"DEL {key}"
        });
    }

    /// <summary>
    /// Delete a user from cache.
    /// 
    /// Redis Command: DEL redis-learn:user:{id}
    /// 
    /// LEARNING POINTS:
    /// - Use when user data is updated in database
    /// - Next GET will trigger cache miss → DB lookup → re-cache
    /// </summary>
    [HttpDelete("user/{id:int}")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var key = CacheKeys.User(id);
        var deleted = await _cacheService.DeleteAsync(key);

        return Ok(new
        {
            CacheKey = key,
            Deleted = deleted,
            Explanation = "User removed from cache. Next request will re-fetch from database."
        });
    }

    // ==========================================================================
    // TTL OPERATIONS - Expiration management
    // ==========================================================================

    /// <summary>
    /// Check if a key exists in cache.
    /// 
    /// Redis Command: EXISTS key
    /// 
    /// LEARNING POINTS:
    /// - Useful for checking before expensive operations
    /// - Doesn't return the value or extend TTL
    /// </summary>
    [HttpGet("exists/{key}")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> Exists(string key)
    {
        var exists = await _cacheService.ExistsAsync(key);

        return Ok(new
        {
            Key = key,
            Exists = exists,
            RedisCommand = $"EXISTS {key}"
        });
    }

    /// <summary>
    /// Get remaining time to live for a key.
    /// 
    /// Redis Command: TTL key
    /// 
    /// LEARNING POINTS:
    /// - Returns -2 if key doesn't exist
    /// - Returns -1 if key has no expiry
    /// - Useful for debugging cache behavior
    /// </summary>
    [HttpGet("ttl/{key}")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetTtl(string key)
    {
        var exists = await _cacheService.ExistsAsync(key);
        var ttl = await _cacheService.GetTtlAsync(key);

        return Ok(new
        {
            Key = key,
            Exists = exists,
            TimeToLive = ttl?.ToString() ?? "No expiration or key doesn't exist",
            SecondsRemaining = ttl?.TotalSeconds,
            RedisCommand = $"TTL {key}"
        });
    }

    /// <summary>
    /// Set or update expiration on an existing key.
    /// 
    /// Redis Command: EXPIRE key seconds
    /// 
    /// LEARNING POINTS:
    /// - Only works on existing keys
    /// - Use to extend cache lifetime for hot data
    /// - Part of cache warming strategies
    /// </summary>
    [HttpPost("expire/{key}")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> SetExpire(string key, [FromQuery] int seconds)
    {
        var exists = await _cacheService.ExistsAsync(key);
        if (!exists)
        {
            return NotFound(new
            {
                Key = key,
                Error = "Key doesn't exist. EXPIRE only works on existing keys.",
                RedisCommand = $"EXPIRE {key} {seconds}"
            });
        }

        var success = await _cacheService.SetExpiryAsync(key, TimeSpan.FromSeconds(seconds));

        return Ok(new
        {
            Key = key,
            NewExpiry = $"{seconds} seconds",
            Success = success,
            RedisCommand = $"EXPIRE {key} {seconds}"
        });
    }

    // ==========================================================================
    // CACHE-ASIDE PATTERN - Most common pattern
    // ==========================================================================

    /// <summary>
    /// Demonstrate the cache-aside (lazy loading) pattern.
    /// 
    /// PATTERN FLOW:
    /// 1. Check cache for value
    /// 2. If found → return (CACHE HIT)
    /// 3. If not found → load from "database"
    /// 4. Store in cache
    /// 5. Return value
    /// 
    /// LEARNING POINTS:
    /// - Most widely used caching pattern
    /// - App is responsible for loading data
    /// - Cache only contains what has been requested
    /// - Works great for read-heavy workloads
    /// </summary>
    [HttpGet("cache-aside/user/{id:int}")]
    [ProducesResponseType(typeof(User), 200)]
    public async Task<IActionResult> GetUserCacheAside(int id)
    {
        var key = CacheKeys.User(id);
        string source = "CACHE";

        var user = await _cacheService.GetOrSetAsync(
            key,
            async () =>
            {
                // Simulate database lookup
                source = "DATABASE (simulated)";
                _logger.LogInformation("Cache miss! Loading user {Id} from database", id);

                // In real app, this would be: await _userRepository.GetByIdAsync(id);
                await Task.Delay(100);  // Simulate DB latency

                return new User
                {
                    Id = id,
                    Name = $"User {id}",
                    Email = $"user{id}@example.com",
                    Age = 25 + (id % 50),
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    Score = id * 100
                };
            },
            CacheDurations.WithJitter(CacheDurations.Medium)  // 15 min with jitter
        );

        return Ok(new
        {
            Source = source,
            CacheKey = key,
            User = user,
            Pattern = "Cache-Aside (Lazy Loading)",
            Explanation = source == "CACHE"
                ? "Data was found in cache - fast response!"
                : "Cache miss - loaded from database and cached for future requests"
        });
    }
}
