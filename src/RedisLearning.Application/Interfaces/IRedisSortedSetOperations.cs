namespace RedisLearning.Application.Interfaces;

/// <summary>
/// Interface for Redis Sorted Set operations.
/// 
/// =============================================================================
/// REDIS SORTED SETS - Ordered Sets with Scores
/// =============================================================================
/// 
/// Sorted Sets are like Sets, but each member has a score.
/// Members are unique, sorted by score (low to high).
/// 
/// KEY PROPERTIES:
/// - Unique members (like Set)
/// - Ordered by score
/// - Scores are doubles (floating point)
/// - O(log N) add/remove/lookup
/// - Can query by score range or rank
/// 
/// COMMON USE CASES:
/// - Leaderboards / Rankings ⭐
/// - Priority queues
/// - Time-series data (score = timestamp)
/// - Rate limiting sliding windows
/// - Scheduling (score = execution time)
/// - Autocomplete with weights
/// - Real-time trending
/// 
/// KEY COMMANDS:
/// - ZADD key score1 member1 [score2 member2 ...]
/// - ZREM key member1 [member2 ...]
/// - ZSCORE key member - Get score
/// - ZRANK key member - Get rank (0-based, low to high)
/// - ZREVRANK key member - Get reverse rank (high to low)
/// - ZRANGE key start stop [WITHSCORES] - Get by rank range
/// - ZREVRANGE key start stop [WITHSCORES] - Reverse order
/// - ZRANGEBYSCORE key min max - Get by score range
/// - ZCOUNT key min max - Count members in score range
/// - ZINCRBY key increment member - Increment score
/// - ZCARD key - Get set size
/// - ZTOP key count - Get top N (ZREVRANGE key 0 N-1)
/// 
/// SCORE SPECIAL VALUES:
/// - +inf: positive infinity
/// - -inf: negative infinity
/// - (score: exclusive (e.g., (100 means > 100)
/// </summary>
public interface IRedisSortedSetOperations
{
    // ==========================================================================
    // ADD OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Add member with score to sorted set.
    /// Redis: ZADD key score member
    /// 
    /// If member exists, score is updated.
    /// Returns true if member was added (not updated).
    /// </summary>
    Task<bool> AddAsync(string key, string member, double score);

    /// <summary>
    /// Add multiple members with scores.
    /// Redis: ZADD key score1 member1 score2 member2 ...
    /// 
    /// Returns number of new members added.
    /// </summary>
    Task<long> AddMultipleAsync(string key, IDictionary<string, double> membersWithScores);

    /// <summary>
    /// Add member only if it doesn't exist.
    /// Redis: ZADD key NX score member
    /// </summary>
    Task<bool> AddIfNotExistsAsync(string key, string member, double score);

    /// <summary>
    /// Update score only if member exists.
    /// Redis: ZADD key XX score member
    /// </summary>
    Task<bool> UpdateIfExistsAsync(string key, string member, double score);

    // ==========================================================================
    // REMOVE OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Remove member(s) from sorted set.
    /// Redis: ZREM key member1 [member2 ...]
    /// 
    /// Returns number of members removed.
    /// </summary>
    Task<long> RemoveAsync(string key, params string[] members);

    /// <summary>
    /// Remove members by rank range.
    /// Redis: ZREMRANGEBYRANK key start stop
    /// 
    /// USE CASE: Remove bottom N from leaderboard
    /// </summary>
    Task<long> RemoveRangeByRankAsync(string key, long start, long stop);

    /// <summary>
    /// Remove members by score range.
    /// Redis: ZREMRANGEBYSCORE key min max
    /// 
    /// USE CASE: Remove old entries (score = timestamp)
    /// </summary>
    Task<long> RemoveRangeByScoreAsync(string key, double minScore, double maxScore);

    // ==========================================================================
    // SCORE OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Get score of member.
    /// Redis: ZSCORE key member
    /// 
    /// Returns null if member doesn't exist.
    /// </summary>
    Task<double?> GetScoreAsync(string key, string member);

    /// <summary>
    /// Increment member's score.
    /// Redis: ZINCRBY key increment member
    /// 
    /// Creates member with score = increment if doesn't exist.
    /// Returns new score.
    /// 
    /// USE CASE: Upvotes, game scores, activity points
    /// </summary>
    Task<double> IncrementScoreAsync(string key, string member, double increment);

    // ==========================================================================
    // RANK OPERATIONS (Position in sorted order)
    // ==========================================================================

    /// <summary>
    /// Get rank of member (0-based, lowest score = rank 0).
    /// Redis: ZRANK key member
    /// 
    /// Returns null if member doesn't exist.
    /// </summary>
    Task<long?> GetRankAsync(string key, string member);

    /// <summary>
    /// Get reverse rank (highest score = rank 0).
    /// Redis: ZREVRANK key member
    /// 
    /// USE CASE: Leaderboard position (1st place = rank 0)
    /// </summary>
    Task<long?> GetReverseRankAsync(string key, string member);

    // ==========================================================================
    // RANGE QUERIES - Get Members
    // ==========================================================================

    /// <summary>
    /// Get members by rank range (low to high score order).
    /// Redis: ZRANGE key start stop
    /// 
    /// start/stop are 0-based indices, -1 = last
    /// </summary>
    Task<IEnumerable<string>> GetRangeByRankAsync(string key, long start, long stop);

    /// <summary>
    /// Get members by rank range with scores.
    /// Redis: ZRANGE key start stop WITHSCORES
    /// </summary>
    Task<IDictionary<string, double>> GetRangeByRankWithScoresAsync(string key, long start, long stop);

    /// <summary>
    /// Get members by rank range in reverse (high to low).
    /// Redis: ZREVRANGE key start stop
    /// 
    /// USE CASE: Top N leaderboard
    /// </summary>
    Task<IEnumerable<string>> GetReverseRangeByRankAsync(string key, long start, long stop);

    /// <summary>
    /// Get top N members with scores (highest first).
    /// Redis: ZREVRANGE key 0 N-1 WITHSCORES
    /// 
    /// LEADERBOARD PATTERN:
    /// Use this to get top 10, top 100 players
    /// </summary>
    Task<IDictionary<string, double>> GetTopWithScoresAsync(string key, int count);

    /// <summary>
    /// Get members by score range.
    /// Redis: ZRANGEBYSCORE key min max
    /// 
    /// USE CASE: Get all users with score > 1000
    /// </summary>
    Task<IEnumerable<string>> GetRangeByScoreAsync(string key, double minScore, double maxScore);

    /// <summary>
    /// Get members by score range with scores.
    /// Redis: ZRANGEBYSCORE key min max WITHSCORES
    /// </summary>
    Task<IDictionary<string, double>> GetRangeByScoreWithScoresAsync(string key, double minScore, double maxScore);

    // ==========================================================================
    // COUNT OPERATIONS
    // ==========================================================================

    /// <summary>
    /// Get total number of members.
    /// Redis: ZCARD key
    /// </summary>
    Task<long> GetCountAsync(string key);

    /// <summary>
    /// Count members with scores in range.
    /// Redis: ZCOUNT key min max
    /// </summary>
    Task<long> GetCountByScoreAsync(string key, double minScore, double maxScore);

    // ==========================================================================
    // LEADERBOARD HELPER METHODS
    // ==========================================================================

    /// <summary>
    /// Update player score and get new rank.
    /// 
    /// Combines ZINCRBY and ZREVRANK for leaderboard updates.
    /// </summary>
    Task<(double NewScore, long Rank)> UpdateScoreAndGetRankAsync(string key, string member, double scoreIncrement);

    /// <summary>
    /// Get player's leaderboard position.
    /// 
    /// Returns rank (1-based for display), score, and total players.
    /// </summary>
    Task<(long Position, double Score, long TotalPlayers)?> GetLeaderboardPositionAsync(string key, string member);
}
