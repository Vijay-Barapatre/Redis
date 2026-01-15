namespace RedisLearning.Domain.Entities;

/// <summary>
/// User entity for demonstrating cache operations.
/// 
/// LEARNING POINT:
/// ----------------
/// This entity will be used to demonstrate:
/// 1. Basic SET/GET operations (cache user by ID)
/// 2. Hash operations (store user as hash fields)
/// 3. JSON serialization (store entire object)
/// 4. Cache-aside pattern (load from DB, cache for future)
/// </summary>
public class User
{
    /// <summary>
    /// Unique identifier for the user.
    /// Used as part of the cache key: redis-learn:user:{Id}
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// User's email address.
    /// Example of a field that might change and require cache invalidation.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// User's full name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// User's age.
    /// Demonstrates numeric field handling in Redis hashes.
    /// </summary>
    public int Age { get; set; }

    /// <summary>
    /// Account creation timestamp.
    /// Demonstrates DateTime handling in cache serialization.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Last update timestamp.
    /// Used to track cache staleness.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Whether the user account is active.
    /// Demonstrates boolean handling in Redis.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// User's score for leaderboard demonstration.
    /// Used with Sorted Sets (ZADD, ZRANK, ZRANGE).
    /// </summary>
    public double Score { get; set; }
}
