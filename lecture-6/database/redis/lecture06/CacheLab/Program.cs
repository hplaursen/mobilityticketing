using System.Text.Json;
using StackExchange.Redis;

if (args is not ([] or ["search"] or ["invalidate"] or ["concurrent"]))
{
    Console.Error.WriteLine("Usage: CacheLab [search|invalidate|concurrent]");
    return 2;
}

var source = new MongoJourneySearch();
var request = new SearchRequest("CPH", "STOP-NORREPORT", "STOP-AIRPORT",
    DateTimeOffset.Parse("2026-10-02T06:00:00Z"),
    DateTimeOffset.Parse("2026-10-02T07:00:00Z"));

var redisPort = Environment.GetEnvironmentVariable("LAB_REDIS_PORT") ?? "6379";
using var redis = await ConnectionMultiplexer.ConnectAsync(new ConfigurationOptions
{
    EndPoints = { $"127.0.0.1:{redisPort}" },
    AbortOnConnectFail = false,
    ConnectRetry = 0,
    ConnectTimeout = 500,
    AsyncTimeout = 500
});
var releaseLock = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "release-lock.lua"));
var cache = new JourneyCache(redis.GetDatabase(), source, releaseLock);
if (args is ["invalidate"])
{
    await cache.InvalidateAsync(request);
    Console.WriteLine("Invalidated");
    return 0;
}

var requests = args is ["concurrent"] ? 8 : 1;
var results = await Task.WhenAll(Enumerable.Range(0, requests).Select(_ => cache.SearchAsync(request)));
foreach (var result in results)
{
    Console.WriteLine($"Cache: {result.Path}");
    Console.WriteLine(JsonSerializer.Serialize(result.Journeys, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
}
Console.WriteLine($"MongoDB calls: {source.Calls}");
return 0;
