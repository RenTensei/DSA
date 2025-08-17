using Testcontainers.Redis;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace DSA.Tests.Testcontainers;

public sealed class RedisCacheTests(ITestOutputHelper output) : TestBase(output), IAsyncLifetime
{
    private readonly RedisContainer _redisContainer = new RedisBuilder()
        .WithImage("redis:7-alpine")
        .Build();

    private IServiceProvider _serviceProvider = null!;

    public async Task InitializeAsync()
    {
        await _redisContainer.StartAsync();

        var services = new ServiceCollection();
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = _redisContainer.GetConnectionString();
        });
        _serviceProvider = services.BuildServiceProvider();
    }

    public async Task DisposeAsync()
    {
        await _redisContainer.DisposeAsync();
        if (_serviceProvider is IDisposable d)
        {
            d.Dispose();
        }
    }

    [Fact]
    public async Task Cache_Miss_Then_Hit()
    {
        var cache = _serviceProvider.GetRequiredService<IDistributedCache>();
        var cacheKey = $"user:{Guid.NewGuid():N}";

        var miss = await cache.GetStringAsync(cacheKey);
        Assert.Null(miss);
        Output.WriteLine("MISS for key {0}", cacheKey);

        await cache.SetStringAsync(cacheKey, "Alice", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        });

        var hit = await cache.GetStringAsync(cacheKey);
        Assert.Equal("Alice", hit);
        Output.WriteLine("HIT for key {0}", cacheKey);
    }

    [Fact]
    public async Task Cache_Expires_After_Ttl()
    {
        var cache = _serviceProvider.GetRequiredService<IDistributedCache>();
        var cacheKey = $"ttl:{Guid.NewGuid():N}";

        await cache.SetStringAsync(cacheKey, "v", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(1)
        });

        var immediate = await cache.GetStringAsync(cacheKey);
        Assert.Equal("v", immediate);

        await Task.Delay(TimeSpan.FromSeconds(2));

        var expired = await cache.GetStringAsync(cacheKey);
        Assert.Null(expired);
    }
}
