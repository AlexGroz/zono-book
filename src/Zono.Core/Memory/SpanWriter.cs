using System.Globalization;
using Zono.Domain.Ordering;

namespace Zono.Core.Memory;

/// <summary>
/// Минималистичный писатель в Span&lt;char&gt;: ни интерполяции строк, ни промежуточных
/// StringBuilder/ToString, ни аллокаций. Каждый метод возвращает false, если места не хватило.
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

    public bool TryWrite(char value)
    {
        if (_position >= _buffer.Length)
        {
            return false;
        }

        _buffer[_position++] = value;
        return true;
    }

    public bool TryWrite(ReadOnlySpan<char> value)
    {
        if (_buffer.Length - _position < value.Length)
        {
            return false;
        }

        value.CopyTo(_buffer[_position..]);
        _position += value.Length;
        return true;
    }

    public bool TryWrite(decimal value, ReadOnlySpan<char> format)
    {
        if (!value.TryFormat(_buffer[_position..], out var written, format, CultureInfo.InvariantCulture))
        {
            return false;
        }

        _position += written;
        return true;
    }

    /// <summary>ISO 8601 ("O") - формат, который не зависит от культуры.</summary>
    public bool TryWrite(DateTimeOffset value)
    {
        if (!value.TryFormat(_buffer[_position..], out var written, "O", CultureInfo.InvariantCulture))
        {
            return false;
        }

        _position += written;
        return true;
    }

    public bool TryWrite(OrderId value)
    {
        if (!value.TryFormat(_buffer[_position..], out var written))
        {
            return false;
        }

        _position += written;
        return true;
    }
}
