using Microsoft.AspNetCore.Mvc;
using RedisLearning.Application.Interfaces;
using RedisLearning.Shared.Constants;

namespace RedisLearning.Api.Controllers;

/// <summary>
/// Controller demonstrating Redis data structure operations.
/// 
/// =============================================================================
/// PHASE 2: REDIS DATA STRUCTURES - API ENDPOINTS
/// =============================================================================
/// 
/// This controller provides endpoints to learn and test:
/// - Hash operations (User Profile use case)
/// - List operations (Queue use case)
/// - Set operations (Unique Visitors use case)
/// - Sorted Set operations (Leaderboard use case)
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DataStructuresController : ControllerBase
{
    private readonly IRedisHashOperations _hashOps;
    private readonly IRedisListOperations _listOps;
    private readonly IRedisSetOperations _setOps;
    private readonly IRedisSortedSetOperations _sortedSetOps;
    private readonly IRedisStringOperations _stringOps;
    private readonly ILogger<DataStructuresController> _logger;

    public DataStructuresController(
        IRedisHashOperations hashOps,
        IRedisListOperations listOps,
        IRedisSetOperations setOps,
        IRedisSortedSetOperations sortedSetOps,
        IRedisStringOperations stringOps,
        ILogger<DataStructuresController> logger)
    {
        _hashOps = hashOps;
        _listOps = listOps;
        _setOps = setOps;
        _sortedSetOps = sortedSetOps;
        _stringOps = stringOps;
        _logger = logger;
    }

    // ==========================================================================
    // STRING OPERATIONS - Counters
    // ==========================================================================

    /// <summary>
    /// Increment a page view counter.
    /// 
    /// USE CASE: Page view tracking, rate limiting counters
    /// 
    /// LEARNING: INCR is atomic! Perfect for counters without race conditions.
    /// </summary>
    [HttpPost("counter/increment/{key}")]
    public async Task<IActionResult> IncrementCounter(string key, [FromQuery] int by = 1)
    {
        var newValue = by == 1
            ? await _stringOps.IncrementAsync(key)
            : await _stringOps.IncrementByAsync(key, by);

        return Ok(new
        {
            Key = key,
            NewValue = newValue,
            RedisCommand = by == 1 ? $"INCR {key}" : $"INCRBY {key} {by}",
            Explanation = "Counter incremented atomically. INCR creates key with value 0 if it doesn't exist."
        });
    }

    /// <summary>
    /// Get current counter value.
    /// </summary>
    [HttpGet("counter/{key}")]
    public async Task<IActionResult> GetCounter(string key)
    {
        var value = await _stringOps.GetAsync(key);
        
        return Ok(new
        {
            Key = key,
            Value = value != null ? long.Parse(value) : 0,
            RedisCommand = $"GET {key}"
        });
    }

    // ==========================================================================
    // HASH OPERATIONS - User Profile
    // ==========================================================================

    /// <summary>
    /// Store user profile as Redis Hash.
    /// 
    /// USE CASE: User profiles, product details, configuration objects.
    /// 
    /// LEARNING: 
    /// - Hashes can store multiple fields under one key
    /// - More efficient than separate keys for each field
    /// - Can update individual fields without rewriting entire object
    /// </summary>
    [HttpPost("hash/user/{userId}")]
    public async Task<IActionResult> SetUserProfile(
        int userId,
        [FromBody] Dictionary<string, string> fields)
    {
        var key = CacheKeys.UserProfile(userId);
        await _hashOps.SetFieldsAsync(key, fields);

        return Ok(new
        {
            CacheKey = key,
            FieldCount = fields.Count,
            RedisCommand = $"HSET {key} {string.Join(" ", fields.Select(kv => $"{kv.Key} {kv.Value}"))}",
            Explanation = "User profile stored as hash. Each property is a field."
        });
    }

    /// <summary>
    /// Get user profile from Redis Hash.
    /// </summary>
    [HttpGet("hash/user/{userId}")]
    public async Task<IActionResult> GetUserProfile(int userId)
    {
        var key = CacheKeys.UserProfile(userId);
        var profile = await _hashOps.GetAllAsync(key);

        if (profile.Count == 0)
        {
            return NotFound(new { CacheKey = key, Message = "User profile not found" });
        }

        return Ok(new
        {
            CacheKey = key,
            Profile = profile,
            RedisCommand = $"HGETALL {key}"
        });
    }

    /// <summary>
    /// Update single field in user profile.
    /// 
    /// LEARNING: Can update one field without fetching/rewriting entire profile!
    /// </summary>
    [HttpPatch("hash/user/{userId}/field")]
    public async Task<IActionResult> UpdateUserField(
        int userId,
        [FromQuery] string field,
        [FromQuery] string value)
    {
        var key = CacheKeys.UserProfile(userId);
        var isNew = await _hashOps.SetFieldAsync(key, field, value);

        return Ok(new
        {
            CacheKey = key,
            Field = field,
            Value = value,
            WasNew = isNew,
            RedisCommand = $"HSET {key} {field} {value}",
            Explanation = isNew ? "New field added" : "Existing field updated"
        });
    }

    /// <summary>
    /// Increment numeric field (e.g., login count).
    /// </summary>
    [HttpPost("hash/user/{userId}/increment")]
    public async Task<IActionResult> IncrementUserField(
        int userId,
        [FromQuery] string field,
        [FromQuery] long by = 1)
    {
        var key = CacheKeys.UserProfile(userId);
        var newValue = await _hashOps.IncrementFieldAsync(key, field, by);

        return Ok(new
        {
            CacheKey = key,
            Field = field,
            NewValue = newValue,
            RedisCommand = $"HINCRBY {key} {field} {by}"
        });
    }

    // ==========================================================================
    // LIST OPERATIONS - Queue
    // ==========================================================================

    /// <summary>
    /// Push task to queue.
    /// 
    /// USE CASE: Background job processing, message queues.
    /// 
    /// LEARNING: LPUSH + RPOP = FIFO queue
    /// </summary>
    [HttpPost("queue/push")]
    public async Task<IActionResult> PushToQueue([FromQuery] string task)
    {
        var key = CacheKeys.TaskQueue;
        var length = await _listOps.LeftPushAsync(key, task);

        return Ok(new
        {
            QueueKey = key,
            Task = task,
            QueueLength = length,
            RedisCommand = $"LPUSH {key} \"{task}\"",
            Explanation = "Task added to front of queue. Workers will RPOP from back (FIFO)."
        });
    }

    /// <summary>
    /// Pop task from queue (process next task).
    /// </summary>
    [HttpPost("queue/pop")]
    public async Task<IActionResult> PopFromQueue()
    {
        var key = CacheKeys.TaskQueue;
        var task = await _listOps.RightPopAsync(key);

        if (task == null)
        {
            return Ok(new { QueueKey = key, Message = "Queue is empty" });
        }

        return Ok(new
        {
            QueueKey = key,
            ProcessedTask = task,
            RedisCommand = $"RPOP {key}",
            Explanation = "Task removed from back of queue for processing."
        });
    }

    /// <summary>
    /// View queue without removing elements.
    /// </summary>
    [HttpGet("queue/peek")]
    public async Task<IActionResult> PeekQueue([FromQuery] int count = 10)
    {
        var key = CacheKeys.TaskQueue;
        var tasks = await _listOps.GetRangeAsync(key, 0, count - 1);
        var length = await _listOps.GetLengthAsync(key);

        return Ok(new
        {
            QueueKey = key,
            Tasks = tasks,
            Showing = tasks.Count(),
            TotalInQueue = length,
            RedisCommand = $"LRANGE {key} 0 {count - 1}"
        });
    }

    // ==========================================================================
    // SET OPERATIONS - Unique Visitors
    // ==========================================================================

    /// <summary>
    /// Track a unique visitor for today.
    /// 
    /// USE CASE: Daily unique visitors, unique actions, deduplication.
    /// 
    /// LEARNING: Sets automatically deduplicate!
    /// </summary>
    [HttpPost("visitors/track")]
    public async Task<IActionResult> TrackVisitor([FromQuery] string visitorId)
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var key = CacheKeys.DailyVisitors(date);
        
        var wasNew = await _setOps.AddAsync(key, visitorId);
        var totalUnique = await _setOps.GetCountAsync(key);

        return Ok(new
        {
            VisitorsKey = key,
            VisitorId = visitorId,
            WasNewVisitor = wasNew > 0,
            TotalUniqueToday = totalUnique,
            RedisCommand = $"SADD {key} {visitorId}",
            Explanation = wasNew > 0 
                ? "New unique visitor recorded" 
                : "Returning visitor (already counted)"
        });
    }

    /// <summary>
    /// Get unique visitor count for a specific date.
    /// </summary>
    [HttpGet("visitors/count")]
    public async Task<IActionResult> GetVisitorCount([FromQuery] string? date = null)
    {
        var targetDate = date != null 
            ? DateOnly.Parse(date) 
            : DateOnly.FromDateTime(DateTime.UtcNow);
        
        var key = CacheKeys.DailyVisitors(targetDate);
        var count = await _setOps.GetCountAsync(key);

        return Ok(new
        {
            Date = targetDate.ToString("yyyy-MM-dd"),
            UniqueVisitors = count,
            RedisCommand = $"SCARD {key}"
        });
    }

    /// <summary>
    /// Check if user is a returning visitor.
    /// </summary>
    [HttpGet("visitors/check/{visitorId}")]
    public async Task<IActionResult> CheckVisitor(string visitorId)
    {
        var today = CacheKeys.DailyVisitors(DateOnly.FromDateTime(DateTime.UtcNow));
        var yesterday = CacheKeys.DailyVisitors(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)));

        var visitedToday = await _setOps.ContainsAsync(today, visitorId);
        var visitedYesterday = await _setOps.ContainsAsync(yesterday, visitorId);

        return Ok(new
        {
            VisitorId = visitorId,
            VisitedToday = visitedToday,
            VisitedYesterday = visitedYesterday,
            IsReturning = visitedYesterday,
            RedisCommand = $"SISMEMBER {today} {visitorId}"
        });
    }

    // ==========================================================================
    // SORTED SET OPERATIONS - Leaderboard
    // ==========================================================================

    /// <summary>
    /// Add or update player score in leaderboard.
    /// 
    /// USE CASE: Game leaderboards, top lists, rankings.
    /// 
    /// LEARNING: Sorted Sets maintain order by score automatically!
    /// </summary>
    [HttpPost("leaderboard/score")]
    public async Task<IActionResult> UpdateScore(
        [FromQuery] string playerId,
        [FromQuery] double score,
        [FromQuery] bool increment = true)
    {
        var key = CacheKeys.Leaderboard;
        double newScore;

        if (increment)
        {
            newScore = await _sortedSetOps.IncrementScoreAsync(key, playerId, score);
        }
        else
        {
            await _sortedSetOps.AddAsync(key, playerId, score);
            newScore = score;
        }

        var rank = await _sortedSetOps.GetReverseRankAsync(key, playerId);

        return Ok(new
        {
            LeaderboardKey = key,
            PlayerId = playerId,
            Score = newScore,
            Rank = (rank ?? 0L) + 1L,  // 1-based for display, default to 0 if null
            RedisCommand = increment 
                ? $"ZINCRBY {key} {score} {playerId}" 
                : $"ZADD {key} {score} {playerId}"
        });
    }

    /// <summary>
    /// Get top N players from leaderboard.
    /// </summary>
    [HttpGet("leaderboard/top")]
    public async Task<IActionResult> GetTopPlayers([FromQuery] int count = 10)
    {
        var key = CacheKeys.Leaderboard;
        var topPlayers = await _sortedSetOps.GetTopWithScoresAsync(key, count);
        var total = await _sortedSetOps.GetCountAsync(key);

        var leaderboard = topPlayers.Select((kv, index) => new
        {
            Rank = index + 1,
            PlayerId = kv.Key,
            Score = kv.Value
        });

        return Ok(new
        {
            LeaderboardKey = key,
            TopPlayers = leaderboard,
            TotalPlayers = total,
            RedisCommand = $"ZREVRANGE {key} 0 {count - 1} WITHSCORES"
        });
    }

    /// <summary>
    /// Get player's leaderboard position.
    /// </summary>
    [HttpGet("leaderboard/player/{playerId}")]
    public async Task<IActionResult> GetPlayerRank(string playerId)
    {
        var key = CacheKeys.Leaderboard;
        var position = await _sortedSetOps.GetLeaderboardPositionAsync(key, playerId);

        if (position == null)
        {
            return NotFound(new
            {
                PlayerId = playerId,
                Message = "Player not found in leaderboard"
            });
        }

        return Ok(new
        {
            PlayerId = playerId,
            Position = position.Value.Position,
            Score = position.Value.Score,
            TotalPlayers = position.Value.TotalPlayers,
            RedisCommands = new[]
            {
                $"ZREVRANK {key} {playerId}",
                $"ZSCORE {key} {playerId}",
                $"ZCARD {key}"
            }
        });
    }

    /// <summary>
    /// Get players around a specific player (neighbors).
    /// </summary>
    [HttpGet("leaderboard/around/{playerId}")]
    public async Task<IActionResult> GetPlayersAround(string playerId, [FromQuery] int range = 2)
    {
        var key = CacheKeys.Leaderboard;
        
        var rank = await _sortedSetOps.GetReverseRankAsync(key, playerId);
        if (rank == null)
        {
            return NotFound(new { PlayerId = playerId, Message = "Player not found" });
        }

        long start = Math.Max(0, rank.Value - (long)range);
        long stop = rank.Value + (long)range;

        var players = await _sortedSetOps.GetRangeByRankWithScoresAsync(key, start, stop);
        var neighbors = players
            .Select((kv, index) => new
            {
                Rank = start + (long)index + 1,
                PlayerId = kv.Key,
                Score = kv.Value,
                IsTargetPlayer = kv.Key == playerId
            })
            .Reverse()  // Descending order (highest score first)
            .ToList();

        return Ok(new
        {
            TargetPlayer = playerId,
            TargetRank = (rank ?? 0L) + 1L,
            Neighbors = neighbors.OrderBy(n => n.Rank),
            RedisCommand = $"ZREVRANGE {key} {start} {stop} WITHSCORES"
        });
    }
}
