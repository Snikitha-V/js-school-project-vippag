using Dapper;
using Microsoft.Data.Sqlite;

namespace backend.Services;

public sealed class HistoryStore
{
    private readonly string _connectionString;

    public HistoryStore()
    {
        _connectionString = new SqliteConnectionStringBuilder { DataSource = "history.db" }.ToString();
        using var conn = new SqliteConnection(_connectionString);
        conn.Execute("CREATE TABLE IF NOT EXISTS samples (tag TEXT, ts INTEGER, value TEXT)");
        conn.Execute("CREATE INDEX IF NOT EXISTS idx_samples_tag_ts ON samples(tag, ts)");
    }

    public async Task AppendAsync(DateTime nowUtc, IEnumerable<TagSample> samples, CancellationToken ct)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);
        using var tx = await conn.BeginTransactionAsync(ct);
        const string sql = "INSERT INTO samples(tag, ts, value) VALUES (@tag, @ts, @value)";
        foreach (var s in samples)
        {
            await conn.ExecuteAsync(sql, new { tag = s.Name, ts = ToUnixMs(s.TimestampUtc), value = s.Value?.ToString() }, tx);
        }
        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<TagSample>> QueryAsync(string tag, DateTime? from, DateTime? to)
    {
        await using var conn = new SqliteConnection(_connectionString);
        var f = from.HasValue ? ToUnixMs(from.Value) : 0;
        var t = to.HasValue ? ToUnixMs(to.Value) : long.MaxValue;
        var rows = await conn.QueryAsync<(long ts, string value)>(
            "SELECT ts, value FROM samples WHERE tag=@tag AND ts BETWEEN @f AND @t ORDER BY ts",
            new { tag, f, t });
        return rows.Select(r => new TagSample(tag, ParseValue(r.value), FromUnixMs(r.ts))).ToList();
    }

    private static long ToUnixMs(DateTime dt) => new DateTimeOffset(dt).ToUnixTimeMilliseconds();
    private static DateTime FromUnixMs(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime;
    private static object ParseValue(string s)
        => double.TryParse(s, out var d) ? d : (object)s;
}
