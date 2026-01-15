namespace RedisLearning.Application.Interfaces;

/// <summary>
/// Interface for Redis List operations.
/// 
/// =============================================================================
/// REDIS LISTS - Double-ended Queues
/// =============================================================================
/// 
/// Lists are linked lists of string values.
/// Max length: 4+ billion elements.
/// 
/// KEY PROPERTIES:
/// - O(1) push/pop at both ends
/// - O(N) for access by index
/// - Maintains insertion order
/// 
/// COMMON USE CASES:
/// - Message queues (FIFO: LPUSH + RPOP)
/// - Task queues / Job processing
/// - Activity feeds (latest N items)
/// - Capped collections (with LTRIM)
/// - Pub/Sub alternative (BLPOP for blocking)
/// 
/// KEY COMMANDS:
/// - LPUSH key value1 [value2 ...] - Add to left (head)
/// - RPUSH key value1 [value2 ...] - Add to right (tail)
/// - LPOP key [count] - Remove from left
/// - RPOP key [count] - Remove from right
/// - LRANGE key start stop - Get range of elements
/// - LLEN key - Get list length
/// - LINDEX key index - Get element by index
/// - LSET key index value - Set element at index
/// - LTRIM key start stop - Trim list to range (capped collection)
/// - LPOS key element - Find position of element
/// - BLPOP/BRPOP key [key ...] timeout - Blocking pop
/// - LMOVE source dest LEFT|RIGHT LEFT|RIGHT - Move between lists
/// 
/// QUEUE PATTERNS:
/// ---------------
/// FIFO Queue: LPUSH (add) + RPOP (process)
/// LIFO Stack: LPUSH (add) + LPOP (process)
/// Reliable Queue: RPOPLPUSH source backup (atomic move)
/// </summary>
public interface IRedisListOperations
{
    // ==========================================================================
    // PUSH OPERATIONS - Add Elements
    // ==========================================================================

    /// <summary>
    /// Add element(s) to the left (head) of list.
    /// Redis: LPUSH key value1 [value2 ...]
    /// 
    /// Returns new length of list.
    /// </summary>
    Task<long> LeftPushAsync(string key, params string[] values);

    /// <summary>
    /// Add element(s) to the right (tail) of list.
    /// Redis: RPUSH key value1 [value2 ...]
    /// 
    /// Returns new length of list.
    /// </summary>
    Task<long> RightPushAsync(string key, params string[] values);

    /// <summary>
    /// Add element to left only if list exists.
    /// Redis: LPUSHX key value
    /// 
    /// USE CASE: Only add to existing queue
    /// </summary>
    Task<long> LeftPushIfExistsAsync(string key, string value);

    /// <summary>
    /// Add element to right only if list exists.
    /// Redis: RPUSHX key value
    /// </summary>
    Task<long> RightPushIfExistsAsync(string key, string value);

    // ==========================================================================
    // POP OPERATIONS - Remove and Return Elements
    // ==========================================================================

    /// <summary>
    /// Remove and return leftmost element.
    /// Redis: LPOP key
    /// 
    /// Returns null if list is empty or doesn't exist.
    /// </summary>
    Task<string?> LeftPopAsync(string key);

    /// <summary>
    /// Remove and return rightmost element.
    /// Redis: RPOP key
    /// </summary>
    Task<string?> RightPopAsync(string key);

    /// <summary>
    /// Remove and return multiple elements from left.
    /// Redis: LPOP key count
    /// </summary>
    Task<IEnumerable<string>> LeftPopMultipleAsync(string key, int count);

    /// <summary>
    /// Remove and return multiple elements from right.
    /// Redis: RPOP key count
    /// </summary>
    Task<IEnumerable<string>> RightPopMultipleAsync(string key, int count);

    // ==========================================================================
    // READ OPERATIONS - Non-destructive Access
    // ==========================================================================

    /// <summary>
    /// Get a range of elements.
    /// Redis: LRANGE key start stop
    /// 
    /// Indices: 0-based, -1 = last, -2 = second last
    /// Example: LRANGE mylist 0 -1 returns all elements
    /// </summary>
    Task<IEnumerable<string>> GetRangeAsync(string key, long start, long stop);

    /// <summary>
    /// Get element by index.
    /// Redis: LINDEX key index
    /// 
    /// O(N) operation - use sparingly for large lists
    /// </summary>
    Task<string?> GetByIndexAsync(string key, long index);

    /// <summary>
    /// Get list length.
    /// Redis: LLEN key
    /// </summary>
    Task<long> GetLengthAsync(string key);

    /// <summary>
    /// Find position of element.
    /// Redis: LPOS key element
    /// 
    /// Returns -1 if not found.
    /// </summary>
    Task<long> GetPositionAsync(string key, string element);

    // ==========================================================================
    // MODIFY OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Set element at index.
    /// Redis: LSET key index value
    /// 
    /// Index must exist - throws error if out of range.
    /// </summary>
    Task SetByIndexAsync(string key, long index, string value);

    /// <summary>
    /// Insert element before or after pivot.
    /// Redis: LINSERT key BEFORE|AFTER pivot value
    /// 
    /// Returns new length, or -1 if pivot not found.
    /// </summary>
    Task<long> InsertAsync(string key, string pivot, string value, bool insertBefore = true);

    /// <summary>
    /// Remove elements equal to value.
    /// Redis: LREM key count value
    /// 
    /// count > 0: remove from head
    /// count < 0: remove from tail
    /// count = 0: remove all occurrences
    /// 
    /// Returns number of removed elements.
    /// </summary>
    Task<long> RemoveAsync(string key, string value, int count = 0);

    /// <summary>
    /// Trim list to specified range (capped collection).
    /// Redis: LTRIM key start stop
    /// 
    /// USE CASE: Keep only last N items (activity feed, logs)
    /// Example: LTRIM mylist -100 -1 keeps last 100 items
    /// </summary>
    Task TrimAsync(string key, long start, long stop);

    // ==========================================================================
    // QUEUE OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Atomically pop from source and push to destination.
    /// Redis: LMOVE source dest LEFT|RIGHT LEFT|RIGHT
    /// 
    /// USE CASE: Reliable queue with backup/processing list
    /// 
    /// Pattern:
    /// 1. LMOVE queue processing RIGHT LEFT
    /// 2. Process item
    /// 3. LREM processing 1 item
    /// 
    /// If processor crashes, items remain in processing list.
    /// </summary>
    Task<string?> MoveAsync(string source, string destination, bool sourceFromRight = true, bool destToLeft = true);

    /// <summary>
    /// Pop from source, push to destination, return element.
    /// Redis: RPOPLPUSH source destination (legacy)
    /// Same as LMOVE source dest RIGHT LEFT
    /// </summary>
    Task<string?> RightPopLeftPushAsync(string source, string destination);
}
