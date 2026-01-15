using System.Reflection;
using Microsoft.Extensions.Logging;
using RedisLearning.Application.Interfaces;
using StackExchange.Redis;

namespace RedisLearning.Infrastructure.Redis.DataStructures;

/// <summary>
/// Redis Hash operations implementation.
/// 
/// =============================================================================
/// PHASE 2: REDIS DATA STRUCTURES - HASHES
/// =============================================================================
/// 
/// Hashes are maps of field-value pairs.
/// Perfect for storing objects!
/// 
/// Example: Storing a user profile
/// Key: user:1000
/// Fields: name, email, age, created_at
/// 
/// MEMORY OPTIMIZATION:
/// - Small hashes (< 512 fields, < 64 bytes each) use ziplist encoding
/// - Very memory efficient for small objects
/// 
/// PERFORMANCE:
/// - HSET/HGET: O(1)
/// - HGETALL: O(N) where N = number of fields
/// 
/// HASH vs JSON STRING:
/// --------------------
/// | Aspect          | Hash              | JSON String     |
/// |-----------------|-------------------|-----------------|
/// | Partial update  | ✅ Update 1 field | ❌ Rewrite all  |
/// | Memory          | ✅ More efficient | ❌ Less efficient|
/// | Complex nesting | ❌ Not supported  | ✅ Supported    |
/// | Cross-language  | ⚠️ Manual mapping | ✅ Easy parsing |
/// </summary>
public class RedisHashOperations : IRedisHashOperations
{
    private readonly IDatabase _database;
    private readonly ILogger<RedisHashOperations> _logger;

    public RedisHashOperations(
        IConnectionMultiplexer redis,
        ILogger<RedisHashOperations> logger)
    {
        _database = redis.GetDatabase();
        _logger = logger;
    }

    // ==========================================================================
    // SINGLE FIELD OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<bool> SetFieldAsync(string key, string field, string value)
    {
        // HSET key field value
        // Returns true if field is NEW
        // Returns false if field was UPDATED
        
        var isNew = await _database.HashSetAsync(key, field, value);
        _logger.LogDebug(
            "HASH SET: {Key}.{Field} = {Value} (New: {IsNew})", 
            key, field, value, isNew);
        return isNew;
    }

    /// <inheritdoc />
    public async Task<string?> GetFieldAsync(string key, string field)
    {
        // HGET key field
        var value = await _database.HashGetAsync(key, field);
        return value.HasValue ? value.ToString() : null;
    }

    /// <inheritdoc />
    public async Task<long> DeleteFieldsAsync(string key, params string[] fields)
    {
        // HDEL key field1 field2 ...
        var redisFields = fields.Select(f => (RedisValue)f).ToArray();
        return await _database.HashDeleteAsync(key, redisFields);
    }

    /// <inheritdoc />
    public async Task<bool> FieldExistsAsync(string key, string field)
    {
        // HEXISTS key field
        return await _database.HashExistsAsync(key, field);
    }

    /// <inheritdoc />
    public async Task<bool> SetFieldIfNotExistsAsync(string key, string field, string value)
    {
        // HSETNX key field value
        // Only sets if field doesn't exist
        return await _database.HashSetAsync(key, field, value, When.NotExists);
    }

    // ==========================================================================
    // MULTIPLE FIELD OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task SetFieldsAsync(string key, IDictionary<string, string> fields)
    {
        // HSET key field1 val1 field2 val2 ...
        // (HMSET is deprecated, use HSET with multiple field-value pairs)
        
        var entries = fields
            .Select(kv => new HashEntry(kv.Key, kv.Value))
            .ToArray();
        
        await _database.HashSetAsync(key, entries);
        _logger.LogDebug("HASH SET MULTIPLE: {Key} with {Count} fields", key, fields.Count);
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, string?>> GetFieldsAsync(string key, params string[] fields)
    {
        // HMGET key field1 field2 ...
        var redisFields = fields.Select(f => (RedisValue)f).ToArray();
        var values = await _database.HashGetAsync(key, redisFields);
        
        var result = new Dictionary<string, string?>();
        for (int i = 0; i < fields.Length; i++)
        {
            result[fields[i]] = values[i].HasValue ? values[i].ToString() : null;
        }
        
        return result;
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, string>> GetAllAsync(string key)
    {
        // HGETALL key
        // ⚠️ WARNING: O(N) operation - be careful with large hashes!
        // For large hashes, use HSCAN instead
        
        var entries = await _database.HashGetAllAsync(key);
        
        return entries.ToDictionary(
            e => e.Name.ToString(),
            e => e.Value.ToString());
    }

    // ==========================================================================
    // HASH METADATA
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> GetLengthAsync(string key)
    {
        // HLEN key
        return await _database.HashLengthAsync(key);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetKeysAsync(string key)
    {
        // HKEYS key
        var keys = await _database.HashKeysAsync(key);
        return keys.Select(k => k.ToString());
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetValuesAsync(string key)
    {
        // HVALS key
        var values = await _database.HashValuesAsync(key);
        return values.Select(v => v.ToString());
    }

    // ==========================================================================
    // NUMERIC OPERATIONS ON FIELDS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> IncrementFieldAsync(string key, string field, long increment = 1)
    {
        // HINCRBY key field increment
        // If field doesn't exist, creates it with value 0 first
        // Returns new value
        
        var result = await _database.HashIncrementAsync(key, field, increment);
        _logger.LogDebug("HASH INCR: {Key}.{Field} += {Inc} = {Result}", 
            key, field, increment, result);
        return result;
    }

    /// <inheritdoc />
    public async Task<double> IncrementFieldFloatAsync(string key, string field, double increment)
    {
        // HINCRBYFLOAT key field increment
        return await _database.HashIncrementAsync(key, field, increment);
    }

    // ==========================================================================
    // OBJECT MAPPING - Store .NET objects as hashes
    // ==========================================================================

    /// <inheritdoc />
    public async Task SetObjectAsync<T>(string key, T obj, TimeSpan? expiry = null) where T : class
    {
        ArgumentNullException.ThrowIfNull(obj);

        // Convert object properties to hash entries
        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var entries = new List<HashEntry>();

        foreach (var prop in properties)
        {
            var value = prop.GetValue(obj);
            if (value != null)
            {
                // Convert value to string representation
                var stringValue = ConvertToString(value);
                entries.Add(new HashEntry(prop.Name, stringValue));
            }
        }

        // Set all fields
        await _database.HashSetAsync(key, entries.ToArray());
        
        // Set expiry if specified
        if (expiry.HasValue)
        {
            await _database.KeyExpireAsync(key, expiry);
        }

        _logger.LogDebug(
            "HASH SET OBJECT: {Key} with {Count} properties, Type: {Type}", 
            key, entries.Count, typeof(T).Name);
    }

    /// <inheritdoc />
    public async Task<T?> GetObjectAsync<T>(string key) where T : class, new()
    {
        var entries = await _database.HashGetAllAsync(key);
        
        if (entries.Length == 0)
        {
            return null;
        }

        var obj = new T();
        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var entry in entries)
        {
            var fieldName = entry.Name.ToString();
            if (properties.TryGetValue(fieldName, out var property) && property.CanWrite)
            {
                try
                {
                    var value = ConvertFromString(entry.Value.ToString(), property.PropertyType);
                    property.SetValue(obj, value);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, 
                        "Failed to set property {Property} on {Type}", 
                        fieldName, typeof(T).Name);
                }
            }
        }

        return obj;
    }

    // ==========================================================================
    // HELPER METHODS
    // ==========================================================================

    private static string ConvertToString(object value)
    {
        return value switch
        {
            DateTime dt => dt.ToString("O"),  // ISO 8601
            DateTimeOffset dto => dto.ToString("O"),
            bool b => b.ToString().ToLower(),
            _ => value.ToString() ?? string.Empty
        };
    }

    private static object? ConvertFromString(string value, Type targetType)
    {
        if (string.IsNullOrEmpty(value))
        {
            return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
        }

        // Handle nullable types
        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        return underlyingType switch
        {
            Type t when t == typeof(string) => value,
            Type t when t == typeof(int) => int.Parse(value),
            Type t when t == typeof(long) => long.Parse(value),
            Type t when t == typeof(double) => double.Parse(value),
            Type t when t == typeof(decimal) => decimal.Parse(value),
            Type t when t == typeof(bool) => bool.Parse(value),
            Type t when t == typeof(DateTime) => DateTime.Parse(value),
            Type t when t == typeof(DateTimeOffset) => DateTimeOffset.Parse(value),
            Type t when t == typeof(Guid) => Guid.Parse(value),
            Type t when t.IsEnum => Enum.Parse(underlyingType, value),
            _ => Convert.ChangeType(value, underlyingType)
        };
    }
}
