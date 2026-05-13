namespace OrderTracking.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
