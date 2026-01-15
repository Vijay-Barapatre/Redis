namespace RedisLearning.Application.Interfaces;

/// <summary>
/// Interface for Redis Set operations.
/// 
/// =============================================================================
/// REDIS SETS - Unordered Collections of Unique Strings
/// =============================================================================
/// 
/// Sets are unordered collections of unique strings.
/// Add, remove, check membership in O(1).
/// 
/// KEY PROPERTIES:
/// - No duplicates (automatic deduplication)
/// - Unordered
/// - O(1) add, remove, check membership
/// - Max 4+ billion members
/// 
/// COMMON USE CASES:
/// - Unique visitors tracking
/// - Tags
/// - Likes (which users liked a post)
/// - Friendships (mutual friends via SINTER)
/// - Online users
/// - IP whitelists/blacklists
/// - Deduplication
/// 
/// KEY COMMANDS:
/// - SADD key member1 [member2 ...] - Add members
/// - SREM key member1 [member2 ...] - Remove members
/// - SISMEMBER key member - Check membership
/// - SMEMBERS key - Get all members (careful with large sets!)
/// - SCARD key - Get set size
/// - SPOP key [count] - Random remove and return
/// - SRANDMEMBER key [count] - Random get (no remove)
/// - SMOVE source dest member - Move member between sets
/// 
/// SET OPERATIONS:
/// - SINTER key1 key2 ... - Intersection
/// - SUNION key1 key2 ... - Union
/// - SDIFF key1 key2 - Difference (in key1 but not key2)
/// - SINTERSTORE dest key1 key2 - Store intersection
/// - SUNIONSTORE dest key1 key2 - Store union
/// - SDIFFSTORE dest key1 key2 - Store difference
/// </summary>
public interface IRedisSetOperations
{
    // ==========================================================================
    // BASIC OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Add one or more members to set.
    /// Redis: SADD key member1 [member2 ...]
    /// 
    /// Returns number of new members added (ignores duplicates).
    /// </summary>
    Task<long> AddAsync(string key, params string[] members);

    /// <summary>
    /// Remove one or more members from set.
    /// Redis: SREM key member1 [member2 ...]
    /// 
    /// Returns number of members removed.
    /// </summary>
    Task<long> RemoveAsync(string key, params string[] members);

    /// <summary>
    /// Check if member exists in set.
    /// Redis: SISMEMBER key member
    /// 
    /// O(1) operation - very fast!
    /// </summary>
    Task<bool> ContainsAsync(string key, string member);

    /// <summary>
    /// Check multiple members for existence.
    /// Redis: SMISMEMBER key member1 member2 ...
    /// 
    /// Returns array of booleans.
    /// </summary>
    Task<IDictionary<string, bool>> ContainsManyAsync(string key, params string[] members);

    // ==========================================================================
    // READ OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Get all members of set.
    /// Redis: SMEMBERS key
    /// 
    /// WARNING: O(N) - for large sets use SSCAN instead
    /// </summary>
    Task<IEnumerable<string>> GetAllAsync(string key);

    /// <summary>
    /// Get number of members in set.
    /// Redis: SCARD key
    /// </summary>
    Task<long> GetCountAsync(string key);

    /// <summary>
    /// Get random member(s) without removing.
    /// Redis: SRANDMEMBER key [count]
    /// 
    /// count > 0: return distinct members
    /// count < 0: allow duplicates
    /// </summary>
    Task<IEnumerable<string>> GetRandomAsync(string key, int count = 1);

    // ==========================================================================
    // POP OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Remove and return random member.
    /// Redis: SPOP key
    /// 
    /// USE CASE: Random selection, lottery
    /// </summary>
    Task<string?> PopRandomAsync(string key);

    /// <summary>
    /// Remove and return multiple random members.
    /// Redis: SPOP key count
    /// </summary>
    Task<IEnumerable<string>> PopRandomMultipleAsync(string key, int count);

    // ==========================================================================
    // MOVE OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Move member from one set to another.
    /// Redis: SMOVE source destination member
    /// 
    /// Atomic operation.
    /// Returns true if member was moved.
    /// </summary>
    Task<bool> MoveAsync(string source, string destination, string member);

    // ==========================================================================
    // SET OPERATIONS - Combining Sets
    // ==========================================================================

    /// <summary>
    /// Get intersection of multiple sets.
    /// Redis: SINTER key1 key2 ...
    /// 
    /// USE CASE: Find mutual friends, common interests
    /// </summary>
    Task<IEnumerable<string>> IntersectAsync(params string[] keys);

    /// <summary>
    /// Get union of multiple sets.
    /// Redis: SUNION key1 key2 ...
    /// 
    /// USE CASE: Combine tags, aggregate users
    /// </summary>
    Task<IEnumerable<string>> UnionAsync(params string[] keys);

    /// <summary>
    /// Get difference (members in first set but not in others).
    /// Redis: SDIFF key1 key2 ...
    /// 
    /// USE CASE: Find unique visitors, missing items
    /// </summary>
    Task<IEnumerable<string>> DifferenceAsync(params string[] keys);

    // ==========================================================================
    // STORE OPERATIONS - Save results to new set
    // ==========================================================================

    /// <summary>
    /// Store intersection result in destination set.
    /// Redis: SINTERSTORE destination key1 key2 ...
    /// 
    /// Returns size of result set.
    /// </summary>
    Task<long> IntersectAndStoreAsync(string destination, params string[] keys);

    /// <summary>
    /// Store union result in destination set.
    /// Redis: SUNIONSTORE destination key1 key2 ...
    /// </summary>
    Task<long> UnionAndStoreAsync(string destination, params string[] keys);

    /// <summary>
    /// Store difference result in destination set.
    /// Redis: SDIFFSTORE destination key1 key2 ...
    /// </summary>
    Task<long> DifferenceAndStoreAsync(string destination, params string[] keys);
}
