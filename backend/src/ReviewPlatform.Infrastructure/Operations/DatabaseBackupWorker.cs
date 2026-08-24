using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewPlatform.Application.Abstractions.Time;

namespace ReviewPlatform.Infrastructure.Operations;

internal sealed class DatabaseBackupWorker(IOptions<BackupOptions> options, IConfiguration configuration,
    IClock clock, ILogger<DatabaseBackupWorker> logger) : BackgroundService
{
    private readonly BackupOptions _options = options.Value;
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is missing.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Automated database backup is disabled.");
            return;
        }
        if (string.IsNullOrWhiteSpace(_options.Directory) || _options.HourUtc is < 0 or > 23)
            throw new InvalidOperationException("DatabaseBackup configuration is invalid.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = clock.UtcNow;
            var next = new DateTimeOffset(now.Year, now.Month, now.Day, _options.HourUtc, 0, 0, TimeSpan.Zero);
            if (next <= now) next = next.AddDays(1);
            await Task.Delay(next - now, stoppingToken);
            try { await BackupAsync(stoppingToken); }
            catch (Exception exception) { logger.LogCritical(exception, "Daily SQL backup failed."); }
        }
    }

    private async Task BackupAsync(CancellationToken cancellationToken)
    {
        var builder = new SqlConnectionStringBuilder(_connectionString);
        var database = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(database)) throw new InvalidOperationException("Database name is missing.");
        var directory = Path.GetFullPath(_options.Directory);
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory, $"{database}-{clock.UtcNow:yyyyMMdd-HHmmss}.bak");
        var escapedDatabase = database.Replace("]", "]]", StringComparison.Ordinal);
        var escapedFile = file.Replace("'", "''", StringComparison.Ordinal);
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandTimeout = 3600;
        command.CommandText = $"BACKUP DATABASE [{escapedDatabase}] TO DISK = N'{escapedFile}' WITH CHECKSUM, COMPRESSION, INIT";
        await command.ExecuteNonQueryAsync(cancellationToken);
        logger.LogInformation("Database backup completed: {BackupFile}", file);

        var threshold = clock.UtcNow.UtcDateTime.AddDays(-Math.Max(1, _options.RetentionDays));
        foreach (var oldFile in Directory.EnumerateFiles(directory, $"{database}-*.bak").Where(x => File.GetLastWriteTimeUtc(x) < threshold))
            File.Delete(oldFile);
    }
}
