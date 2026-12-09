using Zono.Application.Abstractions;

namespace Zono.Infrastructure.Time;

/// <summary>Единственное место в решении, где читаются системные часы.</summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
