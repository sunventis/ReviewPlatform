namespace ReviewPlatform.Infrastructure.Operations;

public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";
    public int PollSeconds { get; init; } = 10;
    public int MaxAttempts { get; init; } = 8;
    public int LockSeconds { get; init; } = 60;
}

public sealed class EmailOptions
{
    public const string SectionName = "Email";
    public bool Enabled { get; init; }
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; } = 587;
    public bool UseSsl { get; init; } = true;
    public string UserName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FromAddress { get; init; } = string.Empty;
    public string FromName { get; init; } = "NPlatform";
}

public sealed class BackupOptions
{
    public const string SectionName = "DatabaseBackup";
    public bool Enabled { get; init; }
    public string Directory { get; init; } = string.Empty;
    public int HourUtc { get; init; } = 1;
    public int RetentionDays { get; init; } = 14;
}

public sealed class MonitoringOptions
{
    public const string SectionName = "Monitoring";
    public string? AlertWebhookUrl { get; init; }
    public int CheckSeconds { get; init; } = 60;
}

public sealed class DataRetentionOptions
{
    public const string SectionName = "DataRetention";
    public bool Enabled { get; init; } = true;
    public int FeedbackPersonalDataDays { get; init; } = 365;
    public int RunHourUtc { get; init; } = 2;
}
