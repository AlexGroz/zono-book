using System.Reflection;
using Zono.Domain.Ordering;

namespace Zono.Domain.Tests.Ordering;

/// <summary>
/// Глава 3: доказательства того, что горячий путь не аллоцирует.
/// Тесты падают, если кто-то вернёт класс вместо struct или добавит "удобный" ToString.
/// </summary>
public sealed class ValueTypeTests
{
    [Fact]
    public void Money_and_order_line_are_value_types()
    {
        Assert.True(typeof(Money).IsValueType);
        Assert.True(typeof(OrderLine).IsValueType);
    }

    [Fact]
    public void Money_is_immutable_no_public_setters()
    {
        var setters = typeof(Money)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.SetMethod is not null)
            .Select(p => p.Name)
            .ToArray();

        Assert.Empty(setters);
    }

    [Fact]
    public void Money_arithmetic_allocates_nothing()
    {
        var price = new Money(19.99m, "RUB");
        var fee = new Money(0.01m, "RUB");

        // Осторожно: GC.KeepAlive(total) упаковал бы struct в object и создал аллокацию.
        Money last = default;
        var allocated = Allocations.Measure(() =>
        {
            var total = Money.Zero("rub");
            for (var i = 0; i < 1_000; i++)
            {
                total = Money.Zero("rub").Add(price).Multiply(2).Add(fee);
            }

            last = total;
        });

        Assert.Equal(0, allocated);
        Assert.Equal(39.99m, last.Amount);
    }

    [Fact]
    public void Order_id_format_and_parse_allocate_nothing()
    {
        var id = OrderId.New();
        Span<char> buffer = stackalloc char[32];

        id.TryFormat(buffer, out var written);
        OrderId.TryParse(buffer[..written], out _);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            id.TryFormat(buffer, out written);
            OrderId.TryParse(buffer[..written], out _);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(32, written);
    }

    [Fact]
    public void Order_id_try_parse_accepts_both_formats()
    {
        var id = OrderId.New();

        Assert.True(OrderId.TryParse(id.ToString(), out var fromCompact));
        Assert.True(OrderId.TryParse(id.Value.ToString(), out var fromCanonical));

        Assert.Equal(id, fromCompact);
        Assert.Equal(id, fromCanonical);
        Assert.False(OrderId.TryParse("not-a-guid", out _));
    }

    [Fact]
    public void Enum_compare_to_object_boxes_the_argument()
    {
        var allocated = Allocations.Measure(() => _ = OrderStatus.Pending.CompareTo(OrderStatus.Confirmed));

        Assert.True(allocated > 0, "Enum.CompareTo(object) упаковывает аргумент: 24+ байт в кучу");
    }

    [Fact]
    public void Struct_equality_does_not_box()
    {
        var left = new Money(10m, "RUB");
        var right = new Money(10m, "RUB");

        var allocated = Allocations.Measure(() => _ = left == right);

        Assert.Equal(0, allocated);
    }
}
