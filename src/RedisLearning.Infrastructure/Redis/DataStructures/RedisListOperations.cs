using Microsoft.Extensions.Logging;
using RedisLearning.Application.Interfaces;
using StackExchange.Redis;

namespace RedisLearning.Infrastructure.Redis.DataStructures;

/// <summary>
/// Redis List operations implementation.
/// 
/// =============================================================================
/// PHASE 2: REDIS DATA STRUCTURES - LISTS
/// =============================================================================
/// 
/// Lists are linked lists of strings.
/// They support operations on both ends (double-ended queue).
/// 
/// Common Patterns:
/// ----------------
/// 1. MESSAGE QUEUE (FIFO):
///    Producer: LPUSH queue message
///    Consumer: RPOP queue
///    
/// 2. STACK (LIFO):
///    Push: LPUSH stack item
///    Pop: LPOP stack
///    
/// 3. CAPPED COLLECTION (Activity Feed):
///    LPUSH feed activity
///    LTRIM feed 0 99  (keep last 100)
///    
/// 4. RELIABLE QUEUE:
///    RPOPLPUSH source processing
///    (If consumer dies, message is in processing list)
///    
/// PERFORMANCE:
/// - LPUSH/RPUSH: O(1) per element
/// - LPOP/RPOP: O(1)
/// - LINDEX: O(N)
/// - LRANGE: O(S+N) where S = start offset, N = number of elements
/// </summary>
public class RedisListOperations : IRedisListOperations
{
    private readonly IDatabase _database;
    private readonly ILogger<RedisListOperations> _logger;

    public RedisListOperations(
        IConnectionMultiplexer redis,
        ILogger<RedisListOperations> logger)
    {
        _database = redis.GetDatabase();
        _logger = logger;
    }

    // ==========================================================================
    // PUSH OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> LeftPushAsync(string key, params string[] values)
    {
        // LPUSH key value1 value2 ...
        // Pushes values to the HEAD (left) of list
        // If multiple values, they are inserted in reverse order
        // Example: LPUSH mylist a b c → [c, b, a]
        
        var redisValues = values.Select(v => (RedisValue)v).ToArray();
        var length = await _database.ListLeftPushAsync(key, redisValues);
        
        _logger.LogDebug(
            "LIST LPUSH: {Key} ← [{Values}], New Length: {Length}", 
            key, string.Join(", ", values), length);
        
        return length;
    }

    /// <inheritdoc />
    public async Task<long> RightPushAsync(string key, params string[] values)
    {
        // RPUSH key value1 value2 ...
        // Pushes values to the TAIL (right) of list
        // Example: RPUSH mylist a b c → [a, b, c]
        
        var redisValues = values.Select(v => (RedisValue)v).ToArray();
        var length = await _database.ListRightPushAsync(key, redisValues);
        
        _logger.LogDebug(
            "LIST RPUSH: {Key} → [{Values}], New Length: {Length}", 
            key, string.Join(", ", values), length);
        
        return length;
    }

    /// <inheritdoc />
    public async Task<long> LeftPushIfExistsAsync(string key, string value)
    {
        // LPUSHX key value
        // Only pushes if list exists (won't create new list)
        return await _database.ListLeftPushAsync(key, value, When.Exists);
    }

    /// <inheritdoc />
    public async Task<long> RightPushIfExistsAsync(string key, string value)
    {
        // RPUSHX key value
        return await _database.ListRightPushAsync(key, value, When.Exists);
    }

    // ==========================================================================
    // POP OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<string?> LeftPopAsync(string key)
    {
        // LPOP key
        // Removes and returns the FIRST element
        
        var value = await _database.ListLeftPopAsync(key);
        
        if (value.HasValue)
        {
            _logger.LogDebug("LIST LPOP: {Key} → {Value}", key, value);
        }
        
        return value.HasValue ? value.ToString() : null;
    }

    /// <inheritdoc />
    public async Task<string?> RightPopAsync(string key)
    {
        // RPOP key
        // Removes and returns the LAST element
        
        var value = await _database.ListRightPopAsync(key);
        return value.HasValue ? value.ToString() : null;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> LeftPopMultipleAsync(string key, int count)
    {
        // LPOP key count
        var values = await _database.ListLeftPopAsync(key, count);
        return values.Select(v => v.ToString());
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> RightPopMultipleAsync(string key, int count)
    {
        // RPOP key count
        var values = await _database.ListRightPopAsync(key, count);
        return values.Select(v => v.ToString());
    }

    // ==========================================================================
    // READ OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetRangeAsync(string key, long start, long stop)
    {
        // LRANGE key start stop
        // Indices: 0 = first, -1 = last, -2 = second last
        // LRANGE key 0 -1 returns ALL elements
        // LRANGE key 0 9 returns first 10 elements
        // LRANGE key -10 -1 returns last 10 elements
        
        var values = await _database.ListRangeAsync(key, start, stop);
        return values.Select(v => v.ToString());
    }

    /// <inheritdoc />
    public async Task<string?> GetByIndexAsync(string key, long index)
    {
        // LINDEX key index
        // ⚠️ O(N) operation - avoid for large lists!
        
        var value = await _database.ListGetByIndexAsync(key, index);
        return value.HasValue ? value.ToString() : null;
    }

    /// <inheritdoc />
    public async Task<long> GetLengthAsync(string key)
    {
        // LLEN key
        return await _database.ListLengthAsync(key);
    }

    /// <inheritdoc />
    public async Task<long> GetPositionAsync(string key, string element)
    {
        // LPOS key element
        // Returns -1 if not found (in newer StackExchange.Redis)
        var position = await _database.ListPositionAsync(key, element);
        return position;
    }

    // ==========================================================================
    // MODIFY OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task SetByIndexAsync(string key, long index, string value)
    {
        // LSET key index value
        // ⚠️ Throws error if index out of range!
        await _database.ListSetByIndexAsync(key, index, value);
    }

    /// <inheritdoc />
    public async Task<long> InsertAsync(string key, string pivot, string value, bool insertBefore = true)
    {
        // LINSERT key BEFORE|AFTER pivot value
        var result = await _database.ListInsertBeforeAsync(key, pivot, value);
        
        if (!insertBefore)
        {
            result = await _database.ListInsertAfterAsync(key, pivot, value);
        }
        
        return result;
    }

    /// <inheritdoc />
    public async Task<long> RemoveAsync(string key, string value, int count = 0)
    {
        // LREM key count value
        // count > 0: Remove elements equal to value moving from head to tail
        // count < 0: Remove elements equal to value moving from tail to head
        // count = 0: Remove all elements equal to value
        
        return await _database.ListRemoveAsync(key, value, count);
    }

    /// <inheritdoc />
    public async Task TrimAsync(string key, long start, long stop)
    {
        // LTRIM key start stop
        // Trims list to specified range
        // 
        // USE CASE: Capped collection (keep last N items)
        // LPUSH mylist newitem
        // LTRIM mylist 0 99  → keeps only 100 items
        //
        // Or keep last N:
        // LTRIM mylist -100 -1  → keeps last 100 items
        
        await _database.ListTrimAsync(key, start, stop);
        _logger.LogDebug("LIST LTRIM: {Key} [{Start}:{Stop}]", key, start, stop);
    }

    // ==========================================================================
    // QUEUE OPERATIONS - Reliable messaging patterns
    // ==========================================================================

    /// <inheritdoc />
    public async Task<string?> MoveAsync(
        string source, 
        string destination, 
        bool sourceFromRight = true, 
        bool destToLeft = true)
    {
        // LMOVE source destination RIGHT|LEFT RIGHT|LEFT
        // Atomically pops from source and pushes to destination
        //
        // RELIABLE QUEUE PATTERN:
        // 1. LMOVE queue processing RIGHT LEFT
        //    (Move from queue to processing list)
        // 2. Process the item
        // 3. LREM processing 1 item
        //    (Remove from processing after success)
        //
        // If consumer crashes, item remains in "processing" for recovery
        
        var sourceSide = sourceFromRight ? ListSide.Right : ListSide.Left;
        var destSide = destToLeft ? ListSide.Left : ListSide.Right;
        
        var value = await _database.ListMoveAsync(source, destination, sourceSide, destSide);
        
        if (value.HasValue)
        {
            _logger.LogDebug(
                "LIST MOVE: {Source} → {Dest}, Value: {Value}", 
                source, destination, value);
        }
        
        return value.HasValue ? value.ToString() : null;
    }

    /// <inheritdoc />
    public async Task<string?> RightPopLeftPushAsync(string source, string destination)
    {
        // RPOPLPUSH source destination (deprecated, use LMOVE)
        // Same as: LMOVE source destination RIGHT LEFT
        return await MoveAsync(source, destination, true, true);
    }
}
