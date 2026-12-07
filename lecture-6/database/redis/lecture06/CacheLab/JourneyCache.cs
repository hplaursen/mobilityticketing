using System.Security.Cryptography;
using System.Text.Json;
using StackExchange.Redis;

public sealed class JourneyCache(IDatabase redis, MongoJourneySearch source, string releaseLock)
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan LockLifetime = TimeSpan.FromSeconds(5);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<(List<Journey> Journeys, string Path)> SearchAsync(SearchRequest request)
    {
        var key = Key(request);
        var lease = key + ":fill";
        var token = Guid.NewGuid().ToString("N");
        try
        {
            var cached = await ReadAsync(key);
            if (cached is not null) return (cached, "hit");

            if (await redis.StringSetAsync(lease, token, LockLifetime, When.NotExists))
            {
                try
                {
                    cached = await ReadAsync(key);
                    if (cached is not null) return (cached, "hit");

                    var journeys = await source.Fetch(request);
                    try
                    {
                        var transaction = redis.CreateTransaction();
                        transaction.AddCondition(Condition.StringEqual(lease, token));
                        var store = transaction.StringSetAsync(key, JsonSerializer.Serialize(journeys, JsonOptions), CacheLifetime);
                        if (await transaction.ExecuteAsync()) await store;
                    }
                    catch (RedisException)
                    {
                        // MongoDB already answered this request; keep that result.
                    }
                    return (journeys, "miss");
                }
                finally
                {
                    try { await redis.ScriptEvaluateAsync(releaseLock, [lease], [token]); }
                    catch (RedisException) { /* The lease expires independently. */ }
                }
            }

            for (var attempt = 0; attempt < 8; attempt++)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50));
                cached = await ReadAsync(key);
                if (cached is not null) return (cached, "hit");
            }
        }
        catch (RedisException)
        {
            return (await source.Fetch(request), "redis-unavailable");
        }

        return (await source.Fetch(request), "fill-wait-expired");
    }

    public Task InvalidateAsync(SearchRequest request)
    {
        var key = Key(request);
        return redis.KeyDeleteAsync([key, key + ":fill"]);
    }

    private async Task<List<Journey>?> ReadAsync(RedisKey key)
    {
        var value = await redis.StringGetAsync(key);
        if (!value.HasValue) return null;
        try { return JsonSerializer.Deserialize<List<Journey>>(value.ToString(), JsonOptions); }
        catch (JsonException) { return null; }
    }

    private static string Key(SearchRequest request)
    {
        var dimensions = JsonSerializer.SerializeToUtf8Bytes(new
        {
            request.CityId, request.FromStopId, request.ToStopId,
            Start = request.Start.UtcTicks, End = request.End.UtcTicks
        });
        return "journey:v1:" + Convert.ToHexString(SHA256.HashData(dimensions));
    }
}
