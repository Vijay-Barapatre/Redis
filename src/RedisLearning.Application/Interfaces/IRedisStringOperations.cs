namespace RedisLearning.Application.Interfaces;

/// <summary>
/// Interface for Redis String operations.
/// 
/// =============================================================================
/// REDIS STRINGS - Most Basic Data Type
/// =============================================================================
/// 
/// Strings in Redis can store:
/// - Text
/// - Binary data (up to 512MB)
/// - Numbers (integers, floats)
/// 
/// COMMON USE CASES:
/// - Caching (most common)
/// - Session storage
/// - Counters (page views, likes)
/// - Rate limiting
/// - Distributed locks
/// 
/// KEY COMMANDS:
/// - SET key value [EX seconds] [PX milliseconds] [NX|XX]
/// - GET key
/// - INCR key / DECR key
/// - INCRBY key increment / DECRBY key decrement
/// - APPEND key value
/// - STRLEN key
/// - GETRANGE key start end
/// - SETRANGE key offset value
/// - MSET key1 val1 key2 val2 ...
/// - MGET key1 key2 ...
/// </summary>
public interface IRedisStringOperations
{
    // ==========================================================================
    // BASIC STRING OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Set a string value.
    /// Redis: SET key value [EX seconds]
    /// </summary>
    Task<bool> SetAsync(string key, string value, TimeSpan? expiry = null);

    /// <summary>
    /// Get a string value.
    /// Redis: GET key
    /// </summary>
    Task<string?> GetAsync(string key);

    /// <summary>
    /// Set value only if key doesn't exist (NX - Not Exists).
    /// Redis: SET key value NX
    /// 
    /// USE CASE: Distributed locks, ensuring unique operations
    /// </summary>
    Task<bool> SetIfNotExistsAsync(string key, string value, TimeSpan? expiry = null);

    /// <summary>
    /// Set value only if key exists (XX - Exists).
    /// Redis: SET key value XX
    /// 
    /// USE CASE: Update only if created
    /// </summary>
    Task<bool> SetIfExistsAsync(string key, string value, TimeSpan? expiry = null);

    // ==========================================================================
    // COUNTER OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Increment integer value by 1.
    /// Redis: INCR key
    /// 
    /// LEARNING POINTS:
    /// - If key doesn't exist, it's set to 0 before incrementing
    /// - Returns new value after increment
    /// - Atomic operation (thread-safe)
    /// - Time complexity: O(1)
    /// 
    /// USE CASES:
    /// - Page view counters
    /// - Rate limiting
    /// - Sequence generators
    /// </summary>
    Task<long> IncrementAsync(string key);

    /// <summary>
    /// Increment integer value by specified amount.
    /// Redis: INCRBY key increment
    /// </summary>
    Task<long> IncrementByAsync(string key, long value);

    /// <summary>
    /// Decrement integer value by 1.
    /// Redis: DECR key
    /// </summary>
    Task<long> DecrementAsync(string key);

    /// <summary>
    /// Decrement integer value by specified amount.
    /// Redis: DECRBY key decrement
    /// </summary>
    Task<long> DecrementByAsync(string key, long value);

    /// <summary>
    /// Increment float value.
    /// Redis: INCRBYFLOAT key increment
    /// 
    /// USE CASE: Currency operations, precise calculations
    /// </summary>
    Task<double> IncrementFloatAsync(string key, double value);

    // ==========================================================================
    // STRING MANIPULATION
    // ==========================================================================

    /// <summary>
    /// Append value to existing string.
    /// Redis: APPEND key value
    /// 
    /// Returns length of string after append.
    /// </summary>
    Task<long> AppendAsync(string key, string value);

    /// <summary>
    /// Get length of string value.
    /// Redis: STRLEN key
    /// </summary>
    Task<long> GetLengthAsync(string key);

    /// <summary>
    /// Get substring of stored value.
    /// Redis: GETRANGE key start end
    /// 
    /// NOTE: Indices are 0-based, -1 means end
    /// </summary>
    Task<string?> GetRangeAsync(string key, long start, long end);

    /// <summary>
    /// Overwrite part of string at offset.
    /// Redis: SETRANGE key offset value
    /// </summary>
    Task<long> SetRangeAsync(string key, long offset, string value);

    // ==========================================================================
    // BATCH OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Set multiple key-value pairs.
    /// Redis: MSET key1 val1 key2 val2 ...
    /// 
    /// LEARNING POINTS:
    /// - Atomic: all or nothing
    /// - More efficient than multiple SET commands
    /// </summary>
    Task<bool> SetMultipleAsync(IDictionary<string, string> keyValues);

    /// <summary>
    /// Get multiple values.
    /// Redis: MGET key1 key2 ...
    /// 
    /// ORDER: Results are in same order as keys
    /// </summary>
    Task<IDictionary<string, string?>> GetMultipleAsync(IEnumerable<string> keys);

    // ==========================================================================
    // ATOMIC OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Get old value and set new value atomically.
    /// Redis: GETSET key value (deprecated, use GETDEL or SET ... GET)
    /// 
    /// USE CASE: Reset counters while retrieving final value
    /// </summary>
    Task<string?> GetSetAsync(string key, string value);
}
