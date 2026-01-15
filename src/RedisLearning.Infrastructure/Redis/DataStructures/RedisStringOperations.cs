using Microsoft.Extensions.Logging;
using RedisLearning.Application.Interfaces;
using StackExchange.Redis;

namespace RedisLearning.Infrastructure.Redis.DataStructures;

/// <summary>
/// Redis String operations implementation.
/// 
/// =============================================================================
/// PHASE 2: REDIS DATA STRUCTURES - STRINGS
/// =============================================================================
/// 
/// Strings are the most basic Redis data type.
/// Despite the name, they can store:
/// - Text strings
/// - Integers (with INCR/DECR)
/// - Floats (with INCRBYFLOAT)
/// - Binary data (images, serialized objects)
/// 
/// MAX SIZE: 512 MB
/// 
/// PERFORMANCE:
/// - SET/GET: O(1)
/// - APPEND: O(1) amortized
/// - GETRANGE: O(N) where N = returned length
/// </summary>
public class RedisStringOperations : IRedisStringOperations
{
    private readonly IDatabase _database;
    private readonly ILogger<RedisStringOperations> _logger;

    public RedisStringOperations(
        IConnectionMultiplexer redis,
        ILogger<RedisStringOperations> logger)
    {
        _database = redis.GetDatabase();
        _logger = logger;
    }

    // ==========================================================================
    // BASIC STRING OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<bool> SetAsync(string key, string value, TimeSpan? expiry = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        
        var result = await _database.StringSetAsync(key, value, expiry, when: When.Always);
        _logger.LogDebug("STRING SET: {Key} = {Value}, Expiry: {Expiry}", key, value, expiry);
        return result;
    }

    /// <inheritdoc />
    public async Task<string?> GetAsync(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        
        var value = await _database.StringGetAsync(key);
        return value.HasValue ? value.ToString() : null;
    }

    /// <inheritdoc />
    public async Task<bool> SetIfNotExistsAsync(string key, string value, TimeSpan? expiry = null)
    {
        // SET key value NX [EX seconds]
        // NX = Only set if Not eXists
        // This is the foundation of distributed locks!
        
        var result = await _database.StringSetAsync(
            key, 
            value, 
            expiry, 
            When.NotExists);  // <-- This is the NX flag
        
        _logger.LogDebug(
            "STRING SET NX: {Key} = {Value}, Created: {Result}", 
            key, value, result);
        
        return result;
    }

    /// <inheritdoc />
    public async Task<bool> SetIfExistsAsync(string key, string value, TimeSpan? expiry = null)
    {
        // SET key value XX
        // XX = Only set if eXists
        
        var result = await _database.StringSetAsync(
            key, 
            value, 
            expiry, 
            When.Exists);
        
        return result;
    }

    // ==========================================================================
    // COUNTER OPERATIONS - Atomic increments
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> IncrementAsync(string key)
    {
        // INCR key
        // If key doesn't exist, it's set to 0 before incrementing
        // Returns: new value after increment
        // ATOMICITY: This is a single atomic operation!
        
        var result = await _database.StringIncrementAsync(key);
        _logger.LogDebug("STRING INCR: {Key} = {Result}", key, result);
        return result;
    }

    /// <inheritdoc />
    public async Task<long> IncrementByAsync(string key, long value)
    {
        // INCRBY key increment
        var result = await _database.StringIncrementAsync(key, value);
        _logger.LogDebug("STRING INCRBY: {Key} += {Value} = {Result}", key, value, result);
        return result;
    }

    /// <inheritdoc />
    public async Task<long> DecrementAsync(string key)
    {
        // DECR key
        var result = await _database.StringDecrementAsync(key);
        return result;
    }

    /// <inheritdoc />
    public async Task<long> DecrementByAsync(string key, long value)
    {
        // DECRBY key decrement
        var result = await _database.StringDecrementAsync(key, value);
        return result;
    }

    /// <inheritdoc />
    public async Task<double> IncrementFloatAsync(string key, double value)
    {
        // INCRBYFLOAT key increment
        // Useful for: currency, percentages, averages
        var result = await _database.StringIncrementAsync(key, value);
        return result;
    }

    // ==========================================================================
    // STRING MANIPULATION
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> AppendAsync(string key, string value)
    {
        // APPEND key value
        // Creates key with empty string if doesn't exist
        // Returns: length of string after append
        
        var result = await _database.StringAppendAsync(key, value);
        return result;
    }

    /// <inheritdoc />
    public async Task<long> GetLengthAsync(string key)
    {
        // STRLEN key
        var result = await _database.StringLengthAsync(key);
        return result;
    }

    /// <inheritdoc />
    public async Task<string?> GetRangeAsync(string key, long start, long end)
    {
        // GETRANGE key start end
        // Indices are 0-based
        // Negative indices: -1 = last char, -2 = second last
        // Example: GETRANGE mykey 0 3 returns first 4 chars
        
        var result = await _database.StringGetRangeAsync(key, start, end);
        return result.HasValue ? result.ToString() : null;
    }

    /// <inheritdoc />
    public async Task<long> SetRangeAsync(string key, long offset, string value)
    {
        // SETRANGE key offset value
        // Overwrites part of string starting at offset
        // Pads with zero-bytes if offset > string length
        // Returns: length of string after modification
        
        var result = await _database.StringSetRangeAsync(key, offset, value);
        return result.IsInteger ? (long)result : 0L;
    }

    // ==========================================================================
    // BATCH OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<bool> SetMultipleAsync(IDictionary<string, string> keyValues)
    {
        // MSET key1 val1 key2 val2 ...
        // Atomic: all keys set at once
        // Never partially fails
        
        var entries = keyValues
            .Select(kv => new KeyValuePair<RedisKey, RedisValue>(kv.Key, kv.Value))
            .ToArray();
        
        return await _database.StringSetAsync(entries);
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, string?>> GetMultipleAsync(IEnumerable<string> keys)
    {
        // MGET key1 key2 ...
        // Returns values in same order as keys
        // Missing keys return nil
        
        var keyArray = keys.ToArray();
        var redisKeys = keyArray.Select(k => (RedisKey)k).ToArray();
        
        var values = await _database.StringGetAsync(redisKeys);
        
        var result = new Dictionary<string, string?>();
        for (int i = 0; i < keyArray.Length; i++)
        {
            result[keyArray[i]] = values[i].HasValue ? values[i].ToString() : null;
        }
        
        return result;
    }

    // ==========================================================================
    // ATOMIC OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<string?> GetSetAsync(string key, string value)
    {
        // GETSET key value (deprecated in Redis 6.2)
        // Use: SET key value GET
        // Atomically sets new value and returns old value
        // Use case: Reset counter and get final value
        
        var oldValue = await _database.StringGetSetAsync(key, value);
        return oldValue.HasValue ? oldValue.ToString() : null;
    }
}
