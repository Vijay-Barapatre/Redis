using Microsoft.Extensions.Logging;
using RedisLearning.Application.Interfaces;
using StackExchange.Redis;

namespace RedisLearning.Infrastructure.Redis.DataStructures;

/// <summary>
/// Redis Set operations implementation.
/// 
/// =============================================================================
/// PHASE 2: REDIS DATA STRUCTURES - SETS
/// =============================================================================
/// 
/// Sets are unordered collections of UNIQUE strings.
/// They support set operations (union, intersection, difference).
/// 
/// KEY CHARACTERISTICS:
/// - No duplicates (adding same value twice = stored once)
/// - Unordered (no guaranteed order)
/// - O(1) add, remove, check membership
/// 
/// Common Use Cases:
/// -----------------
/// 1. UNIQUE VISITORS:
///    SADD visitors:2024-01-15 user123
///    SCARD visitors:2024-01-15  → unique count
///    
/// 2. TAGS:
///    SADD article:123:tags redis caching performance
///    SMEMBERS article:123:tags  → all tags
///    
/// 3. MUTUAL FRIENDS:
///    SINTER user:1:friends user:2:friends  → common friends
///    
/// 4. ONLINE USERS:
///    SADD online:users user123
///    SREM online:users user123
///    SISMEMBER online:users user123
///    
/// 5. DEDUPLICATION:
///    Before processing, check SISMEMBER processed:items itemId
/// </summary>
public class RedisSetOperations : IRedisSetOperations
{
    private readonly IDatabase _database;
    private readonly ILogger<RedisSetOperations> _logger;

    public RedisSetOperations(
        IConnectionMultiplexer redis,
        ILogger<RedisSetOperations> logger)
    {
        _database = redis.GetDatabase();
        _logger = logger;
    }

    // ==========================================================================
    // BASIC OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> AddAsync(string key, params string[] members)
    {
        // SADD key member1 member2 ...
        // Returns number of NEW members added (ignores existing)
        
        var values = members.Select(m => (RedisValue)m).ToArray();
        var added = await _database.SetAddAsync(key, values);
        
        _logger.LogDebug(
            "SET ADD: {Key} ← [{Members}], New: {Added}", 
            key, string.Join(", ", members), added);
        
        return added;
    }

    /// <inheritdoc />
    public async Task<long> RemoveAsync(string key, params string[] members)
    {
        // SREM key member1 member2 ...
        var values = members.Select(m => (RedisValue)m).ToArray();
        return await _database.SetRemoveAsync(key, values);
    }

    /// <inheritdoc />
    public async Task<bool> ContainsAsync(string key, string member)
    {
        // SISMEMBER key member
        // O(1) - very fast membership check!
        return await _database.SetContainsAsync(key, member);
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, bool>> ContainsManyAsync(string key, params string[] members)
    {
        // SMISMEMBER key member1 member2 ...
        // Check multiple members in single call
        
        var result = new Dictionary<string, bool>();
        
        // StackExchange.Redis doesn't have native SMISMEMBER
        // So we use pipelining for efficiency
        var tasks = members.Select(async m => 
            new { Member = m, Exists = await _database.SetContainsAsync(key, m) });
        
        var results = await Task.WhenAll(tasks);
        
        foreach (var r in results)
        {
            result[r.Member] = r.Exists;
        }
        
        return result;
    }

    // ==========================================================================
    // READ OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetAllAsync(string key)
    {
        // SMEMBERS key
        // ⚠️ O(N) - be careful with large sets!
        // For large sets, use SSCAN
        
        var members = await _database.SetMembersAsync(key);
        return members.Select(m => m.ToString());
    }

    /// <inheritdoc />
    public async Task<long> GetCountAsync(string key)
    {
        // SCARD key
        return await _database.SetLengthAsync(key);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetRandomAsync(string key, int count = 1)
    {
        // SRANDMEMBER key count
        // count > 0: return distinct random members
        // count < 0: allow repeats (abs(count) members returned)
        
        var members = await _database.SetRandomMembersAsync(key, count);
        return members.Select(m => m.ToString());
    }

    // ==========================================================================
    // POP OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<string?> PopRandomAsync(string key)
    {
        // SPOP key
        // Removes and returns random member
        // Use case: Lottery, random selection with removal
        
        var member = await _database.SetPopAsync(key);
        return member.HasValue ? member.ToString() : null;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> PopRandomMultipleAsync(string key, int count)
    {
        // SPOP key count
        var members = await _database.SetPopAsync(key, count);
        return members.Select(m => m.ToString());
    }

    // ==========================================================================
    // MOVE OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<bool> MoveAsync(string source, string destination, string member)
    {
        // SMOVE source destination member
        // Atomic: removes from source, adds to destination
        return await _database.SetMoveAsync(source, destination, member);
    }

    // ==========================================================================
    // SET OPERATIONS - Combining Sets
    // ==========================================================================

    /// <inheritdoc />
    public async Task<IEnumerable<string>> IntersectAsync(params string[] keys)
    {
        // SINTER key1 key2 ...
        // Returns members that exist in ALL sets
        // 
        // USE CASES:
        // - Mutual friends: SINTER user:1:friends user:2:friends
        // - Common tags: SINTER article:1:tags article:2:tags
        // - Users with all permissions: SINTER perm:read perm:write
        
        var redisKeys = keys.Select(k => (RedisKey)k).ToArray();
        var result = await _database.SetCombineAsync(SetOperation.Intersect, redisKeys);
        
        _logger.LogDebug(
            "SET INTERSECT: [{Keys}] → {Count} members", 
            string.Join(", ", keys), result.Length);
        
        return result.Select(r => r.ToString());
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> UnionAsync(params string[] keys)
    {
        // SUNION key1 key2 ...
        // Returns all members from all sets (deduplicated)
        //
        // USE CASES:
        // - All tags from multiple articles
        // - All users who liked any post
        
        var redisKeys = keys.Select(k => (RedisKey)k).ToArray();
        var result = await _database.SetCombineAsync(SetOperation.Union, redisKeys);
        return result.Select(r => r.ToString());
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> DifferenceAsync(params string[] keys)
    {
        // SDIFF key1 key2 ...
        // Returns members in first set that are NOT in other sets
        //
        // USE CASES:
        // - Friends I have that user2 doesn't have
        // - Unique visitors today not yesterday: SDIFF visitors:today visitors:yesterday
        
        var redisKeys = keys.Select(k => (RedisKey)k).ToArray();
        var result = await _database.SetCombineAsync(SetOperation.Difference, redisKeys);
        return result.Select(r => r.ToString());
    }

    // ==========================================================================
    // STORE OPERATIONS - Save result to new set
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> IntersectAndStoreAsync(string destination, params string[] keys)
    {
        // SINTERSTORE destination key1 key2 ...
        // Stores intersection result in destination set
        // Returns size of resulting set
        
        var redisKeys = keys.Select(k => (RedisKey)k).ToArray();
        return await _database.SetCombineAndStoreAsync(
            SetOperation.Intersect, destination, redisKeys);
    }

    /// <inheritdoc />
    public async Task<long> UnionAndStoreAsync(string destination, params string[] keys)
    {
        // SUNIONSTORE destination key1 key2 ...
        var redisKeys = keys.Select(k => (RedisKey)k).ToArray();
        return await _database.SetCombineAndStoreAsync(
            SetOperation.Union, destination, redisKeys);
    }

    /// <inheritdoc />
    public async Task<long> DifferenceAndStoreAsync(string destination, params string[] keys)
    {
        // SDIFFSTORE destination key1 key2 ...
        var redisKeys = keys.Select(k => (RedisKey)k).ToArray();
        return await _database.SetCombineAndStoreAsync(
            SetOperation.Difference, destination, redisKeys);
    }
}
