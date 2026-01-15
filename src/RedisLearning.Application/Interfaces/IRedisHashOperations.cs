namespace RedisLearning.Application.Interfaces;

/// <summary>
/// Interface for Redis Hash operations.
/// 
/// =============================================================================
/// REDIS HASHES - Object-like Storage
/// =============================================================================
/// 
/// Hashes are maps between string fields and string values.
/// Perfect for representing objects!
/// 
/// MEMORY ADVANTAGE:
/// - More memory efficient than storing a serialized object
/// - Can update individual fields without rewriting entire object
/// - Small hashes (< 512 fields, < 64 bytes each) use special encoding
/// 
/// COMMON USE CASES:
/// - User profiles
/// - Product details
/// - Configuration objects
/// - Session data with multiple attributes
/// 
/// KEY COMMANDS:
/// - HSET key field value [field value ...]
/// - HGET key field
/// - HGETALL key
/// - HMSET key field1 val1 field2 val2 (deprecated, use HSET)
/// - HMGET key field1 field2 ...
/// - HDEL key field1 field2 ...
/// - HEXISTS key field
/// - HLEN key
/// - HKEYS key / HVALS key
/// - HINCRBY key field increment
/// - HSETNX key field value
/// 
/// WHEN TO USE HASH vs STRING (JSON):
/// -----------------------------------
/// Use HASH when:
/// - You need to update individual fields frequently
/// - Memory optimization is critical
/// - Object has many fields but you access few at a time
/// 
/// Use STRING (JSON) when:
/// - You always read/write entire object
/// - Object structure is complex (nested)
/// - You need cross-language compatibility
/// </summary>
public interface IRedisHashOperations
{
    // ==========================================================================
    // SINGLE FIELD OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Set a field in a hash.
    /// Redis: HSET key field value
    /// 
    /// Returns true if field is new, false if updated.
    /// </summary>
    Task<bool> SetFieldAsync(string key, string field, string value);

    /// <summary>
    /// Get a field from a hash.
    /// Redis: HGET key field
    /// 
    /// Returns null if hash or field doesn't exist.
    /// </summary>
    Task<string?> GetFieldAsync(string key, string field);

    /// <summary>
    /// Delete one or more fields from hash.
    /// Redis: HDEL key field1 field2 ...
    /// 
    /// Returns number of fields removed.
    /// </summary>
    Task<long> DeleteFieldsAsync(string key, params string[] fields);

    /// <summary>
    /// Check if field exists in hash.
    /// Redis: HEXISTS key field
    /// </summary>
    Task<bool> FieldExistsAsync(string key, string field);

    /// <summary>
    /// Set field only if it doesn't exist.
    /// Redis: HSETNX key field value
    /// 
    /// USE CASE: Initialize with default value only if not set
    /// </summary>
    Task<bool> SetFieldIfNotExistsAsync(string key, string field, string value);

    // ==========================================================================
    // MULTIPLE FIELD OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Set multiple fields at once.
    /// Redis: HSET key field1 val1 field2 val2 ...
    /// </summary>
    Task SetFieldsAsync(string key, IDictionary<string, string> fields);

    /// <summary>
    /// Get multiple fields at once.
    /// Redis: HMGET key field1 field2 ...
    /// </summary>
    Task<IDictionary<string, string?>> GetFieldsAsync(string key, params string[] fields);

    /// <summary>
    /// Get all fields and values.
    /// Redis: HGETALL key
    /// 
    /// WARNING: For large hashes, consider HSCAN instead
    /// </summary>
    Task<IDictionary<string, string>> GetAllAsync(string key);

    // ==========================================================================
    // HASH METADATA
    // ==========================================================================

    /// <summary>
    /// Get number of fields in hash.
    /// Redis: HLEN key
    /// </summary>
    Task<long> GetLengthAsync(string key);

    /// <summary>
    /// Get all field names.
    /// Redis: HKEYS key
    /// </summary>
    Task<IEnumerable<string>> GetKeysAsync(string key);

    /// <summary>
    /// Get all values.
    /// Redis: HVALS key
    /// </summary>
    Task<IEnumerable<string>> GetValuesAsync(string key);

    // ==========================================================================
    // NUMERIC OPERATIONS ON FIELDS
    // ==========================================================================

    /// <summary>
    /// Increment integer field.
    /// Redis: HINCRBY key field increment
    /// 
    /// USE CASE: Update user score, page count, etc.
    /// </summary>
    Task<long> IncrementFieldAsync(string key, string field, long increment = 1);

    /// <summary>
    /// Increment float field.
    /// Redis: HINCRBYFLOAT key field increment
    /// </summary>
    Task<double> IncrementFieldFloatAsync(string key, string field, double increment);

    // ==========================================================================
    // OBJECT MAPPING (Convenience Methods)
    // ==========================================================================

    /// <summary>
    /// Store an object as a Redis hash.
    /// Converts object properties to hash fields.
    /// 
    /// USE CASE: Storing user profiles, product details
    /// </summary>
    /// <typeparam name="T">Object type</typeparam>
    /// <param name="key">Hash key</param>
    /// <param name="obj">Object to store</param>
    /// <param name="expiry">Optional expiration</param>
    Task SetObjectAsync<T>(string key, T obj, TimeSpan? expiry = null) where T : class;

    /// <summary>
    /// Retrieve an object from a Redis hash.
    /// Maps hash fields back to object properties.
    /// </summary>
    /// <typeparam name="T">Object type</typeparam>
    /// <param name="key">Hash key</param>
    /// <returns>Reconstructed object or null</returns>
    Task<T?> GetObjectAsync<T>(string key) where T : class, new();
}
