using OrderTracking.Application.Abstractions;

namespace OrderTracking.Infrastructure.Time;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
