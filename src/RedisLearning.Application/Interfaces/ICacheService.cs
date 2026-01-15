namespace RedisLearning.Application.Interfaces;

/// <summary>
/// Core cache service interface for basic Redis operations.
/// 
/// DESIGN PRINCIPLES:
/// -------------------
/// 1. Abstraction: Hide Redis implementation details
/// 2. Testability: Easy to mock in unit tests
/// 3. Async: All operations are asynchronous
/// 4. Cancellation: Support for cancellation tokens
/// 5. Generic: Support for any serializable type
/// 
/// WHY INTERFACE MATTERS:
/// -----------------------
/// - Swap implementations (Redis → MemoryCache → Azure Redis)
/// - Unit test business logic without Redis
/// - Follow Dependency Inversion Principle (SOLID)
/// </summary>
public interface ICacheService
{
    // ==========================================================================
    // BASIC STRING OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Store a value in cache with optional expiration.
    /// 
    /// Redis Command: SET key value [EX seconds]
    /// 
    /// LEARNING POINTS:
    /// - SET overwrites existing values
    /// - Without expiry, data persists until evicted or deleted
    /// - Use expiry to prevent stale data
    /// </summary>
    /// <typeparam name="T">Type of value to store</typeparam>
    /// <param name="key">Cache key</param>
    /// <param name="value">Value to cache</param>
    /// <param name="expiry">Optional expiration time</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if successful</returns>
    Task<bool> SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieve a value from cache.
    /// 
    /// Redis Command: GET key
    /// 
    /// LEARNING POINTS:
    /// - Returns null if key doesn't exist
    /// - Deserialization happens automatically
    /// - Cache miss should trigger DB lookup (cache-aside pattern)
    /// </summary>
    /// <typeparam name="T">Expected type of cached value</typeparam>
    /// <param name="key">Cache key</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Cached value or default</returns>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete a value from cache.
    /// 
    /// Redis Command: DEL key
    /// 
    /// LEARNING POINTS:
    /// - Use for explicit cache invalidation
    /// - Returns true even if key didn't exist
    /// - Essential for write-through and cache busting patterns
    /// </summary>
    /// <param name="key">Cache key to delete</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if key was deleted</returns>
    Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if a key exists in cache.
    /// 
    /// Redis Command: EXISTS key
    /// 
    /// LEARNING POINTS:
    /// - Useful for checking before expensive operations
    /// - Doesn't extend TTL or return value
    /// </summary>
    /// <param name="key">Cache key to check</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if key exists</returns>
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    // ==========================================================================
    // TTL OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Set expiration time on an existing key.
    /// 
    /// Redis Command: EXPIRE key seconds
    /// 
    /// LEARNING POINTS:
    /// - Only works on existing keys
    /// - Useful for extending cache lifetime
    /// - Can reset expiration on frequently accessed data
    /// </summary>
    /// <param name="key">Cache key</param>
    /// <param name="expiry">New expiration time</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if expiry was set</returns>
    Task<bool> SetExpiryAsync(string key, TimeSpan expiry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get remaining time to live for a key.
    /// 
    /// Redis Command: TTL key
    /// 
    /// LEARNING POINTS:
    /// - Returns null if key doesn't exist
    /// - Returns -1 if key has no expiry
    /// - Useful for debugging cache behavior
    /// </summary>
    /// <param name="key">Cache key</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Time remaining or null</returns>
    Task<TimeSpan?> GetTtlAsync(string key, CancellationToken cancellationToken = default);

    // ==========================================================================
    // BATCH OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Delete multiple keys at once.
    /// 
    /// Redis Command: DEL key1 key2 key3 ...
    /// 
    /// LEARNING POINTS:
    /// - More efficient than multiple single deletes
    /// - Use for bulk cache invalidation
    /// - Pattern matching not supported (use SCAN + DEL for patterns)
    /// </summary>
    /// <param name="keys">Keys to delete</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of keys deleted</returns>
    Task<long> DeleteManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get multiple values at once.
    /// 
    /// Redis Command: MGET key1 key2 key3 ...
    /// 
    /// LEARNING POINTS:
    /// - Single round-trip for multiple keys
    /// - Order of results matches order of keys
    /// - Missing keys return null in result
    /// </summary>
    /// <typeparam name="T">Expected type of cached values</typeparam>
    /// <param name="keys">Keys to retrieve</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Dictionary of key-value pairs</returns>
    Task<IDictionary<string, T?>> GetManyAsync<T>(IEnumerable<string> keys, CancellationToken cancellationToken = default);

    // ==========================================================================
    // UTILITY OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Get or set a value with the cache-aside pattern.
    /// 
    /// PATTERN: Cache-Aside (Lazy Loading)
    /// 1. Check cache for value
    /// 2. If found, return cached value
    /// 3. If not found, call factory to get value
    /// 4. Store in cache and return
    /// 
    /// LEARNING POINTS:
    /// - Most common caching pattern
    /// - Handles cache misses gracefully
    /// - Factory only called on cache miss
    /// </summary>
    /// <typeparam name="T">Type of value</typeparam>
    /// <param name="key">Cache key</param>
    /// <param name="factory">Factory to create value on cache miss</param>
    /// <param name="expiry">Cache expiration time</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Cached or freshly retrieved value</returns>
    Task<T?> GetOrSetAsync<T>(
        string key,
        Func<Task<T?>> factory,
        TimeSpan? expiry = null,
        CancellationToken cancellationToken = default);
}
