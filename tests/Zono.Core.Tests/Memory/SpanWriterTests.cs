using Zono.Core.Memory;
using Zono.Domain.Ordering;

namespace Zono.Core.Tests.Memory;

public sealed class SpanWriterTests
{
    [Fact]
    public void Writes_mixed_content_into_buffer()
    {
        var createdAt = new DateTimeOffset(2026, 1, 1, 0, 5, 0, TimeSpan.Zero);
        var id = OrderId.Parse("0190f0a0b1c2d3e4f5061728394a5b6c");
        Span<char> buffer = stackalloc char[128];
        var writer = new SpanWriter(buffer);

        Assert.True(writer.TryWrite("order="));
        Assert.True(writer.TryWrite(id));
        Assert.True(writer.TryWrite(';'));
        Assert.True(writer.TryWrite(1234.5m, "0.00"));
        Assert.True(writer.TryWrite(';'));
        Assert.True(writer.TryWrite(createdAt));

        Assert.Equal(
            "order=0190f0a0b1c2d3e4f5061728394a5b6c;1234.50;2026-01-01T00:05:00.0000000+00:00",
            writer.AsSpan().ToString());
    }

    [Fact]
    public void Returns_false_when_buffer_is_too_small()
    {
        Span<char> buffer = stackalloc char[4];
        var writer = new SpanWriter(buffer);

        Assert.True(writer.TryWrite("abc"));
        Assert.False(writer.TryWrite("de"));
        Assert.Equal("abc", writer.AsSpan().ToString());
    }

    [Fact]
    public void Writing_allocates_nothing()
    {
        Span<char> buffer = stackalloc char[256];
        var id = OrderId.New();
        var createdAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        static void Write(Span<char> target, OrderId orderId, DateTimeOffset at)
        {
            var writer = new SpanWriter(target);
            writer.TryWrite(orderId);
            writer.TryWrite(',');
            writer.TryWrite(99.99m, "0.00");
            writer.TryWrite(',');
            writer.TryWrite(at);
        }

        Write(buffer, id, createdAt);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            Write(buffer, id, createdAt);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
