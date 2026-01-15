namespace RedisLearning.Shared.Constants;

/// <summary>
/// Centralized cache key strategy to avoid magic strings.
/// 
/// WHY THIS MATTERS:
/// -----------------
/// 1. Consistency: All cache keys follow the same pattern
/// 2. Maintainability: Change key format in one place
/// 3. Debugging: Easy to identify which service owns a key
/// 4. Collision Prevention: Prefixes prevent key conflicts
/// 5. TTL Management: Related keys can be grouped for bulk operations
/// 
/// KEY NAMING CONVENTION:
/// ----------------------
/// {prefix}:{entity}:{identifier}:{variant}
/// 
/// Examples:
/// - redis-learn:user:123 (user with ID 123)
/// - redis-learn:product:456:details (product details)
/// - redis-learn:leaderboard:weekly (weekly leaderboard)
/// </summary>
public static class CacheKeys
{
    // ==========================================================================
    // CACHE KEY PREFIX
    // ==========================================================================
    // Use a unique prefix to avoid collisions with other applications
    // sharing the same Redis instance.
    // ==========================================================================
    private const string Prefix = "redis-learn";

    // ==========================================================================
    // USER CACHE KEYS
    // ==========================================================================
    /// <summary>
    /// Cache key for a single user by ID.
    /// Pattern: redis-learn:user:{id}
    /// </summary>
    public static string User(int id) => $"{Prefix}:user:{id}";

    /// <summary>
    /// Cache key for a single user by ID (string).
    /// Pattern: redis-learn:user:{id}
    /// </summary>
    public static string User(string id) => $"{Prefix}:user:{id}";

    /// <summary>
    /// Cache key for user profile (hash).
    /// Pattern: redis-learn:user:{id}:profile
    /// </summary>
    public static string UserProfile(int id) => $"{Prefix}:user:{id}:profile";

    /// <summary>
    /// Cache key for all users list.
    /// Pattern: redis-learn:users:all
    /// </summary>
    public static string AllUsers => $"{Prefix}:users:all";

    // ==========================================================================
    // PRODUCT CACHE KEYS
    // ==========================================================================
    /// <summary>
    /// Cache key for a single product by ID.
    /// Pattern: redis-learn:product:{id}
    /// </summary>
    public static string Product(int id) => $"{Prefix}:product:{id}";

    /// <summary>
    /// Cache key for product details.
    /// Pattern: redis-learn:product:{id}:details
    /// </summary>
    public static string ProductDetails(int id) => $"{Prefix}:product:{id}:details";

    /// <summary>
    /// Cache key for all products list.
    /// Pattern: redis-learn:products:all
    /// </summary>
    public static string AllProducts => $"{Prefix}:products:all";

    /// <summary>
    /// Cache key for products by category.
    /// Pattern: redis-learn:products:category:{categoryId}
    /// </summary>
    public static string ProductsByCategory(int categoryId) => $"{Prefix}:products:category:{categoryId}";

    // ==========================================================================
    // SESSION CACHE KEYS
    // ==========================================================================
    /// <summary>
    /// Cache key for user session.
    /// Pattern: redis-learn:session:{sessionId}
    /// </summary>
    public static string Session(string sessionId) => $"{Prefix}:session:{sessionId}";

    // ==========================================================================
    // LEADERBOARD CACHE KEYS (Sorted Sets)
    // ==========================================================================
    /// <summary>
    /// Cache key for global leaderboard.
    /// Pattern: redis-learn:leaderboard
    /// </summary>
    public static string Leaderboard => $"{Prefix}:leaderboard";

    /// <summary>
    /// Cache key for game-specific leaderboard.
    /// Pattern: redis-learn:leaderboard:{gameId}
    /// </summary>
    public static string GameLeaderboard(string gameId) => $"{Prefix}:leaderboard:{gameId}";

    // ==========================================================================
    // QUEUE CACHE KEYS (Lists)
    // ==========================================================================
    /// <summary>
    /// Cache key for task queue.
    /// Pattern: redis-learn:queue:tasks
    /// </summary>
    public static string TaskQueue => $"{Prefix}:queue:tasks";

    /// <summary>
    /// Cache key for notification queue.
    /// Pattern: redis-learn:queue:notifications
    /// </summary>
    public static string NotificationQueue => $"{Prefix}:queue:notifications";

    // ==========================================================================
    // UNIQUE VISITORS CACHE KEYS (Sets)
    // ==========================================================================
    /// <summary>
    /// Cache key for daily unique visitors.
    /// Pattern: redis-learn:visitors:{date}
    /// </summary>
    public static string DailyVisitors(DateOnly date) => $"{Prefix}:visitors:{date:yyyy-MM-dd}";
    
    /// <summary>
    /// Cache key for hourly unique visitors.
    /// Pattern: redis-learn:visitors:{date}:{hour}
    /// </summary>
    public static string HourlyVisitors(DateTime dateTime) => $"{Prefix}:visitors:{dateTime:yyyy-MM-dd}:{dateTime.Hour}";

    // ==========================================================================
    // RATE LIMITING CACHE KEYS
    // ==========================================================================
    /// <summary>
    /// Cache key for rate limiting by IP.
    /// Pattern: redis-learn:ratelimit:{ip}
    /// </summary>
    public static string RateLimit(string ip) => $"{Prefix}:ratelimit:{ip}";

    /// <summary>
    /// Cache key for rate limiting by user.
    /// Pattern: redis-learn:ratelimit:user:{userId}
    /// </summary>
    public static string UserRateLimit(string userId) => $"{Prefix}:ratelimit:user:{userId}";

    // ==========================================================================
    // DISTRIBUTED LOCK KEYS
    // ==========================================================================
    /// <summary>
    /// Cache key for distributed lock.
    /// Pattern: redis-learn:lock:{resource}
    /// </summary>
    public static string Lock(string resource) => $"{Prefix}:lock:{resource}";

    // ==========================================================================
    // FEATURE FLAGS CACHE KEYS
    // ==========================================================================
    /// <summary>
    /// Cache key for feature flag.
    /// Pattern: redis-learn:feature:{featureName}
    /// </summary>
    public static string FeatureFlag(string featureName) => $"{Prefix}:feature:{featureName}";

    // ==========================================================================
    // IDEMPOTENCY KEYS
    // ==========================================================================
    /// <summary>
    /// Cache key for idempotency check.
    /// Pattern: redis-learn:idempotency:{requestId}
    /// </summary>
    public static string Idempotency(string requestId) => $"{Prefix}:idempotency:{requestId}";

    // ==========================================================================
    // PUB/SUB CHANNELS
    // ==========================================================================
    /// <summary>
    /// Channel for cache invalidation events.
    /// </summary>
    public static string CacheInvalidationChannel => $"{Prefix}:channel:cache-invalidation";

    /// <summary>
    /// Channel for real-time notifications.
    /// </summary>
    public static string NotificationChannel => $"{Prefix}:channel:notifications";
}
