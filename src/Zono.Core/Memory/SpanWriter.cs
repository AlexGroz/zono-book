using Zono.Domain.Ordering;

namespace Zono.Core.Memory;

/// <summary>
/// Писатель в Span&lt;char&gt; без аллокаций. TODO (глава 3): TryWrite для текста,
/// чисел, дат и OrderId.
/// </summary>
public ref struct SpanWriter
{
    private readonly Span<char> _buffer;
    private int _position;

    public SpanWriter(Span<char> buffer)
    {
        _buffer = buffer;
        _position = 0;
    }

    public readonly int Written => _position;

    public readonly ReadOnlySpan<char> AsSpan() => _buffer[.._position];

    public bool TryWrite(char value) =>
        throw new NotImplementedException("Глава 3: SpanWriter.TryWrite(char)");

    public bool TryWrite(ReadOnlySpan<char> value) =>
        throw new NotImplementedException("Глава 3: SpanWriter.TryWrite(text)");

    public bool TryWrite(decimal value, ReadOnlySpan<char> format) =>
        throw new NotImplementedException("Глава 3: SpanWriter.TryWrite(decimal)");

    public bool TryWrite(DateTimeOffset value) =>
        throw new NotImplementedException("Глава 3: SpanWriter.TryWrite(DateTimeOffset)");

    public bool TryWrite(OrderId value) =>
        throw new NotImplementedException("Глава 3: SpanWriter.TryWrite(OrderId)");
}
