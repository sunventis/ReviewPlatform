namespace ReviewPlatform.Application.Abstractions.Time;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
