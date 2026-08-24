using ReviewPlatform.Application.Abstractions.Time;

namespace ReviewPlatform.Infrastructure.Time;

internal sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
