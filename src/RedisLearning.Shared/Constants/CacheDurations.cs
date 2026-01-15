namespace RedisLearning.Shared.Constants;

/// <summary>
/// Centralized cache duration constants.
/// 
/// WHY CENTRALIZE TTL VALUES:
/// ---------------------------
/// 1. Consistency: All TTL values are defined in one place
/// 2. Easy tuning: Adjust cache durations without hunting through code
/// 3. Documentation: Clear explanation of why each duration was chosen
/// 4. Environment-specific: Can be overridden via configuration
/// 
/// TTL STRATEGY CONSIDERATIONS:
/// -----------------------------
/// - Too short: More cache misses, higher DB load
/// - Too long: Stale data, memory pressure
/// - Balance based on: Data volatility, memory budget, consistency requirements
/// </summary>
public static class CacheDurations
{
    // ==========================================================================
    // SHORT-LIVED CACHE (seconds to minutes)
    // ==========================================================================
    // Use for: Frequently changing data, real-time displays
    // ==========================================================================
    
    /// <summary>
    /// 30 seconds - For highly volatile data (e.g., stock prices, live scores)
    /// </summary>
    public static TimeSpan UltraShort => TimeSpan.FromSeconds(30);
    
    /// <summary>
    /// 1 minute - For frequently updated data (e.g., shopping cart counts)
    /// </summary>
    public static TimeSpan VeryShort => TimeSpan.FromMinutes(1);
    
    /// <summary>
    /// 5 minutes - Standard short cache (e.g., user session data)
    /// </summary>
    public static TimeSpan Short => TimeSpan.FromMinutes(5);

    // ==========================================================================
    // MEDIUM-LIVED CACHE (minutes to hours)
    // ==========================================================================
    // Use for: Semi-static data, API responses, aggregated data
    // ==========================================================================
    
    /// <summary>
    /// 15 minutes - For moderately changing data (e.g., product listings)
    /// </summary>
    public static TimeSpan Medium => TimeSpan.FromMinutes(15);
    
    /// <summary>
    /// 30 minutes - For less frequently changing data (e.g., user profiles)
    /// </summary>
    public static TimeSpan MediumLong => TimeSpan.FromMinutes(30);
    
    /// <summary>
    /// 1 hour - Standard cache duration for most data
    /// </summary>
    public static TimeSpan Hour => TimeSpan.FromHours(1);

    // ==========================================================================
    // LONG-LIVED CACHE (hours to days)
    // ==========================================================================
    // Use for: Static data, configuration, reference data
    // ==========================================================================
    
    /// <summary>
    /// 6 hours - For rarely changing data (e.g., categories, settings)
    /// </summary>
    public static TimeSpan Long => TimeSpan.FromHours(6);
    
    /// <summary>
    /// 24 hours - For static data (e.g., translations, static content)
    /// </summary>
    public static TimeSpan Day => TimeSpan.FromDays(1);
    
    /// <summary>
    /// 7 days - For very static data (e.g., country lists, enums)
    /// </summary>
    public static TimeSpan Week => TimeSpan.FromDays(7);

    // ==========================================================================
    // SPECIAL DURATIONS
    // ==========================================================================
    
    /// <summary>
    /// 10 seconds - For distributed locks (short-lived)
    /// </summary>
    public static TimeSpan LockTimeout => TimeSpan.FromSeconds(10);
    
    /// <summary>
    /// 1 minute - For rate limiting windows
    /// </summary>
    public static TimeSpan RateLimitWindow => TimeSpan.FromMinutes(1);
    
    /// <summary>
    /// 24 hours - For idempotency keys
    /// </summary>
    public static TimeSpan IdempotencyWindow => TimeSpan.FromHours(24);

    // ==========================================================================
    // TTL JITTER - PREVENTING CACHE STAMPEDE
    // ==========================================================================
    // Cache stampede occurs when many cached items expire simultaneously,
    // causing a flood of database requests. Jitter adds randomness to TTL
    // to distribute expiration times.
    // ==========================================================================
    
    private static readonly Random _random = new();

    /// <summary>
    /// Add random jitter to TTL to prevent cache stampede.
    /// Adds +/- 10% randomness to the base duration.
    /// 
    /// Example: 1 hour TTL becomes 54-66 minutes
    /// 
    /// WHY THIS MATTERS:
    /// -----------------
    /// Without jitter, if 1000 cache entries are set at the same time
    /// with the same TTL, they all expire together, causing:
    /// 1. Database spike
    /// 2. Increased latency
    /// 3. Potential system overload
    /// 
    /// With jitter, expirations are spread out over time.
    /// </summary>
    /// <param name="baseDuration">The base cache duration</param>
    /// <returns>Duration with random jitter applied</returns>
    public static TimeSpan WithJitter(TimeSpan baseDuration)
    {
        // Calculate jitter range: +/- 10% of base duration
        var jitterRange = baseDuration.TotalMilliseconds * 0.1;
        
        // Generate random offset between -jitterRange and +jitterRange
        var jitter = (_random.NextDouble() * 2 - 1) * jitterRange;
        
        // Return duration with jitter applied
        return TimeSpan.FromMilliseconds(baseDuration.TotalMilliseconds + jitter);
    }

    /// <summary>
    /// Add random jitter up to a maximum percentage.
    /// </summary>
    /// <param name="baseDuration">The base cache duration</param>
    /// <param name="maxJitterPercent">Maximum jitter percentage (0-100)</param>
    /// <returns>Duration with random jitter applied</returns>
    public static TimeSpan WithJitter(TimeSpan baseDuration, int maxJitterPercent)
    {
        var jitterRange = baseDuration.TotalMilliseconds * (maxJitterPercent / 100.0);
        var jitter = (_random.NextDouble() * 2 - 1) * jitterRange;
        return TimeSpan.FromMilliseconds(baseDuration.TotalMilliseconds + jitter);
    }
}
