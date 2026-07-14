using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ispvu.Core;
using Microsoft.Data.Sqlite;

namespace Ispvu.Agent;

internal sealed class MeasurementRepository
{
    private readonly string _connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = LocalPaths.DatabaseFile,
        Mode = SqliteOpenMode.ReadWriteCreate,
        Cache = SqliteCacheMode.Shared
    }.ToString();

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await ExecuteAsync(connection, """
            CREATE TABLE IF NOT EXISTS measurements (
                id TEXT PRIMARY KEY,
                timestamp TEXT NOT NULL,
                payload TEXT NOT NULL,
                previous_hash TEXT,
                record_hash TEXT NOT NULL
            );
            """, cancellationToken);
        await ExecuteAsync(connection, "CREATE INDEX IF NOT EXISTS ix_measurements_timestamp ON measurements(timestamp DESC);", cancellationToken);
        await ExecuteAsync(connection, """
            CREATE TABLE IF NOT EXISTS settings (
                id INTEGER PRIMARY KEY CHECK (id = 1),
                payload TEXT NOT NULL
            );
            """, cancellationToken);

        await using var seed = connection.CreateCommand();
        seed.CommandText = "INSERT OR IGNORE INTO settings(id, payload) VALUES(1, $payload);";
        seed.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(new MeasurementSettings(), JsonOptions));
        await seed.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<SpeedTestResult> AddAsync(SpeedTestResult result, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        string? previousHash = null;
        await using (var previous = connection.CreateCommand())
        {
            previous.CommandText = "SELECT record_hash FROM measurements ORDER BY timestamp DESC LIMIT 1;";
            previousHash = (await previous.ExecuteScalarAsync(cancellationToken)) as string;
        }

        var unsigned = result with { PreviousHash = previousHash, RecordHash = null };
        var payload = JsonSerializer.Serialize(unsigned, JsonOptions);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes((previousHash ?? string.Empty) + payload))).ToLowerInvariant();
        var signed = unsigned with { RecordHash = hash };
        payload = JsonSerializer.Serialize(signed, JsonOptions);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO measurements(id, timestamp, payload, previous_hash, record_hash)
            VALUES($id, $timestamp, $payload, $previousHash, $recordHash);
            """;
        command.Parameters.AddWithValue("$id", signed.Id.ToString());
        command.Parameters.AddWithValue("$timestamp", signed.Timestamp.ToString("O"));
        command.Parameters.AddWithValue("$payload", payload);
        command.Parameters.AddWithValue("$previousHash", (object?)previousHash ?? DBNull.Value);
        command.Parameters.AddWithValue("$recordHash", hash);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return signed;
    }

    public async Task<IReadOnlyList<SpeedTestResult>> GetRecentAsync(int limit = 500, CancellationToken cancellationToken = default)
    {
        var results = new List<SpeedTestResult>();
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT payload FROM measurements ORDER BY timestamp DESC LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", Math.Clamp(limit, 1, 10_000));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var item = JsonSerializer.Deserialize<SpeedTestResult>(reader.GetString(0), JsonOptions);
            if (item is not null) results.Add(item);
        }
        return results;
    }

    public async Task<MeasurementSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT payload FROM settings WHERE id = 1;";
        var payload = (string?)await command.ExecuteScalarAsync(cancellationToken);
        return payload is null
            ? new MeasurementSettings()
            : JsonSerializer.Deserialize<MeasurementSettings>(payload, JsonOptions) ?? new MeasurementSettings();
    }

    public async Task SaveSettingsAsync(MeasurementSettings settings, CancellationToken cancellationToken = default)
    {
        var normalized = settings with
        {
            IntervalMinutes = Math.Clamp(settings.IntervalMinutes, 15, 1440),
            DownloadBytes = Math.Clamp(settings.DownloadBytes, 1_000_000, 100_000_000),
            UploadBytes = Math.Clamp(settings.UploadBytes, 250_000, 20_000_000)
        };
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE settings SET payload = $payload WHERE id = 1;";
        command.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(normalized, JsonOptions));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

