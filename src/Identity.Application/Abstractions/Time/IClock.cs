namespace Identity.Application.Abstractions.Time;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
