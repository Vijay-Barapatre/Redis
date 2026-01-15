namespace RedisLearning.Domain.Entities;

/// <summary>
/// Product entity for demonstrating cache operations.
/// 
/// LEARNING POINT:
/// ----------------
/// This entity will be used to demonstrate:
/// 1. Cache-aside pattern for product catalog
/// 2. Write-through caching when product is updated
/// 3. Cache invalidation when price changes
/// 4. Category-based cache grouping
/// </summary>
public class Product
{
    /// <summary>
    /// Unique identifier for the product.
    /// Cache key: redis-learn:product:{Id}
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Product name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Product description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Product price.
    /// Demonstrates decimal handling in cache serialization.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Available stock quantity.
    /// Frequently updated - good candidate for short TTL or no caching.
    /// </summary>
    public int StockQuantity { get; set; }

    /// <summary>
    /// Product category ID.
    /// Used for category-based cache grouping: redis-learn:products:category:{CategoryId}
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// Category name (denormalized for display).
    /// </summary>
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>
    /// Product image URL.
    /// </summary>
    public string ImageUrl { get; set; } = string.Empty;

    /// <summary>
    /// Whether the product is available for sale.
    /// </summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>
    /// Product creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Last update timestamp.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Average rating (1-5).
    /// Demonstrates aggregated data caching.
    /// </summary>
    public double AverageRating { get; set; }

    /// <summary>
    /// Total number of reviews.
    /// </summary>
    public int ReviewCount { get; set; }
}
