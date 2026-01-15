using Microsoft.Extensions.Logging;
using RedisLearning.Application.Interfaces;
using StackExchange.Redis;

namespace RedisLearning.Infrastructure.Redis.DataStructures;

/// <summary>
/// Redis Sorted Set operations implementation.
/// 
/// =============================================================================
/// PHASE 2: REDIS DATA STRUCTURES - SORTED SETS (ZSETS)
/// =============================================================================
/// 
/// Sorted Sets combine Set uniqueness with ordering by score.
/// Each member has a score (double), sorted low to high.
/// 
/// CHARACTERISTICS:
/// - Unique members (like Set)
/// - Ordered by score (ascending)
/// - O(log N) for add/remove/lookup
/// - Can query by rank OR by score range
/// 
/// ⭐ THE PERFECT LEADERBOARD DATA STRUCTURE ⭐
/// 
/// Common Use Cases:
/// -----------------
/// 1. GAME LEADERBOARDS:
///    ZADD leaderboard 1500 "player1" 2000 "player2"
///    ZREVRANGE leaderboard 0 9  → Top 10 players
///    ZRANK leaderboard "player1"  → Your position
///    
/// 2. PRIORITY QUEUES:
///    ZADD tasks priority task_id
///    ZPOPMIN tasks  → Get highest priority (lowest score)
///    
/// 3. TIME-SERIES DATA:
///    ZADD temperatures timestamp "sensor:reading"
///    ZRANGEBYSCORE temperatures 1704067200 1704153600  → Data in time range
///    
/// 4. RATE LIMITING (Sliding Window):
///    ZADD requests:user123 timestamp request_id
///    ZREMRANGEBYSCORE requests:user123 0 (now - window)
///    ZCARD requests:user123  → Current request count
///    
/// 5. AUTOCOMPLETE WITH RANKING:
///    ZADD suggestions popularity "suggestion"
///    → Higher popularity = higher score = more relevant
/// </summary>
public class RedisSortedSetOperations : IRedisSortedSetOperations
{
    private readonly IDatabase _database;
    private readonly ILogger<RedisSortedSetOperations> _logger;

    public RedisSortedSetOperations(
        IConnectionMultiplexer redis,
        ILogger<RedisSortedSetOperations> logger)
    {
        _database = redis.GetDatabase();
        _logger = logger;
    }

    // ==========================================================================
    // ADD OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<bool> AddAsync(string key, string member, double score)
    {
        // ZADD key score member
        // Returns true if member is NEW
        // Returns false if member existed (score updated)
        
        var added = await _database.SortedSetAddAsync(key, member, score);
        
        _logger.LogDebug(
            "ZSET ADD: {Key}[{Member}] = {Score} (New: {Added})", 
            key, member, score, added);
        
        return added;
    }

    /// <inheritdoc />
    public async Task<long> AddMultipleAsync(string key, IDictionary<string, double> membersWithScores)
    {
        // ZADD key score1 member1 score2 member2 ...
        
        var entries = membersWithScores
            .Select(kv => new SortedSetEntry(kv.Key, kv.Value))
            .ToArray();
        
        return await _database.SortedSetAddAsync(key, entries);
    }

    /// <inheritdoc />
    public async Task<bool> AddIfNotExistsAsync(string key, string member, double score)
    {
        // ZADD key NX score member
        return await _database.SortedSetAddAsync(key, member, score, When.NotExists);
    }

    /// <inheritdoc />
    public async Task<bool> UpdateIfExistsAsync(string key, string member, double score)
    {
        // ZADD key XX score member
        return await _database.SortedSetAddAsync(key, member, score, When.Exists);
    }

    // ==========================================================================
    // REMOVE OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> RemoveAsync(string key, params string[] members)
    {
        // ZREM key member1 member2 ...
        var values = members.Select(m => (RedisValue)m).ToArray();
        return await _database.SortedSetRemoveAsync(key, values);
    }

    /// <inheritdoc />
    public async Task<long> RemoveRangeByRankAsync(string key, long start, long stop)
    {
        // ZREMRANGEBYRANK key start stop
        // Removes all elements with rank between start and stop
        // Use case: Remove bottom N from leaderboard
        return await _database.SortedSetRemoveRangeByRankAsync(key, start, stop);
    }

    /// <inheritdoc />
    public async Task<long> RemoveRangeByScoreAsync(string key, double minScore, double maxScore)
    {
        // ZREMRANGEBYSCORE key min max
        // Use case: Remove old entries (score = timestamp)
        return await _database.SortedSetRemoveRangeByScoreAsync(key, minScore, maxScore);
    }

    // ==========================================================================
    // SCORE OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<double?> GetScoreAsync(string key, string member)
    {
        // ZSCORE key member
        return await _database.SortedSetScoreAsync(key, member);
    }

    /// <inheritdoc />
    public async Task<double> IncrementScoreAsync(string key, string member, double increment)
    {
        // ZINCRBY key increment member
        // If member doesn't exist, creates with score = increment
        // Returns new score
        //
        // USE CASES:
        // - Upvotes: ZINCRBY posts:upvotes 1 "post:123"
        // - Game points: ZINCRBY leaderboard 100 "player1"
        // - Activity tracking: ZINCRBY user:activity 1 "user:123"
        
        var newScore = await _database.SortedSetIncrementAsync(key, member, increment);
        
        _logger.LogDebug(
            "ZSET INCR: {Key}[{Member}] += {Inc} = {NewScore}", 
            key, member, increment, newScore);
        
        return newScore;
    }

    // ==========================================================================
    // RANK OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long?> GetRankAsync(string key, string member)
    {
        // ZRANK key member
        // Returns 0-based rank (lowest score = rank 0)
        return await _database.SortedSetRankAsync(key, member);
    }

    /// <inheritdoc />
    public async Task<long?> GetReverseRankAsync(string key, string member)
    {
        // ZREVRANK key member
        // Returns 0-based rank (highest score = rank 0)
        // PERFECT FOR LEADERBOARDS!
        return await _database.SortedSetRankAsync(key, member, Order.Descending);
    }

    // ==========================================================================
    // RANGE QUERIES
    // ==========================================================================

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetRangeByRankAsync(string key, long start, long stop)
    {
        // ZRANGE key start stop
        var values = await _database.SortedSetRangeByRankAsync(key, start, stop);
        return values.Select(v => v.ToString());
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, double>> GetRangeByRankWithScoresAsync(string key, long start, long stop)
    {
        // ZRANGE key start stop WITHSCORES
        var entries = await _database.SortedSetRangeByRankWithScoresAsync(key, start, stop);
        return entries.ToDictionary(e => e.Element.ToString(), e => e.Score);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetReverseRangeByRankAsync(string key, long start, long stop)
    {
        // ZREVRANGE key start stop
        // Returns members from highest to lowest score
        var values = await _database.SortedSetRangeByRankAsync(key, start, stop, Order.Descending);
        return values.Select(v => v.ToString());
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, double>> GetTopWithScoresAsync(string key, int count)
    {
        // ZREVRANGE key 0 count-1 WITHSCORES
        // Returns top N members with their scores
        // 
        // LEADERBOARD EXAMPLE:
        // var top10 = await GetTopWithScoresAsync("game:leaderboard", 10);
        // foreach (var (player, score) in top10)
        //     Console.WriteLine($"{player}: {score} points");
        
        var entries = await _database.SortedSetRangeByRankWithScoresAsync(
            key, 0, (long)count - 1, Order.Descending);
        
        return entries.ToDictionary(e => e.Element.ToString(), e => e.Score);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetRangeByScoreAsync(string key, double minScore, double maxScore)
    {
        // ZRANGEBYSCORE key min max
        var values = await _database.SortedSetRangeByScoreAsync(key, minScore, maxScore);
        return values.Select(v => v.ToString());
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, double>> GetRangeByScoreWithScoresAsync(
        string key, double minScore, double maxScore)
    {
        // ZRANGEBYSCORE key min max WITHSCORES
        var entries = await _database.SortedSetRangeByScoreWithScoresAsync(key, minScore, maxScore);
        return entries.ToDictionary(e => e.Element.ToString(), e => e.Score);
    }

    // ==========================================================================
    // COUNT OPERATIONS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<long> GetCountAsync(string key)
    {
        // ZCARD key
        return await _database.SortedSetLengthAsync(key);
    }

    /// <inheritdoc />
    public async Task<long> GetCountByScoreAsync(string key, double minScore, double maxScore)
    {
        // ZCOUNT key min max
        return await _database.SortedSetLengthAsync(key, minScore, maxScore);
    }

    // ==========================================================================
    // LEADERBOARD HELPERS
    // ==========================================================================

    /// <inheritdoc />
    public async Task<(double NewScore, long Rank)> UpdateScoreAndGetRankAsync(
        string key, string member, double scoreIncrement)
    {
        // Atomic update score and get new rank
        // Useful for real-time leaderboard updates
        
        var newScore = await IncrementScoreAsync(key, member, scoreIncrement);
        var rank = await GetReverseRankAsync(key, member) ?? -1L;
        
        _logger.LogDebug(
            "LEADERBOARD UPDATE: {Key}[{Member}] Score={Score}, Rank={Rank}", 
            key, member, newScore, rank + 1L);
        
        return (newScore, rank);
    }

    /// <inheritdoc />
    public async Task<(long Position, double Score, long TotalPlayers)?> GetLeaderboardPositionAsync(
        string key, string member)
    {
        // Get player's complete leaderboard status
        // Position is 1-based for display (rank is 0-based internally)
        
        var score = await GetScoreAsync(key, member);
        if (!score.HasValue)
        {
            return null;  // Player not in leaderboard
        }
        
        var rank = await GetReverseRankAsync(key, member);
        var total = await GetCountAsync(key);
        
        // Convert 0-based rank to 1-based position for display
        var position = (rank ?? 0L) + 1L;
        
        return (position, score.Value, total);
    }
}
