using Zono.Application.Orders;
using Zono.Application.Orders.Formatting;
using Zono.Domain.Ordering;

namespace Zono.Application.Tests.Orders.Formatting;

public sealed class OrderSummaryFormattingTests
{
    private static readonly OrderId KnownId = OrderId.Parse("0190f0a0b1c2d3e4f5061728394a5b6c");

    private static OrderSummary Summary(int index, OrderStatus status = OrderStatus.Pending, decimal total = 100.5m) => new(
        index == 0 ? KnownId : OrderId.New(),
        $"cust-{index}",
        status,
        "RUB",
        total,
        new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddMinutes(index),
        1);

    [Fact]
    public void Try_format_writes_expected_csv_row()
    {
        Span<char> buffer = stackalloc char[OrderSummaryFormatter.MaxRowLength];

        Assert.True(OrderSummaryFormatter.TryFormat(Summary(0, OrderStatus.Paid), buffer, out var written));

        Assert.Equal(
            "0190f0a0b1c2d3e4f5061728394a5b6c,cust-0,Paid,100.50,2026-01-01T00:00:00.0000000+00:00\n",
            buffer[..written].ToString());
    }

    [Fact]
    public void Try_format_returns_false_and_writes_nothing_when_buffer_is_small()
    {
        Span<char> buffer = stackalloc char[8];

        Assert.False(OrderSummaryFormatter.TryFormat(Summary(0), buffer, out var written));
        Assert.Equal(0, written);
    }

    [Fact]
    public void Try_format_allocates_nothing()
    {
        var summary = Summary(3, OrderStatus.Confirmed, 123456.78m);
        Span<char> buffer = stackalloc char[OrderSummaryFormatter.MaxRowLength];

        OrderSummaryFormatter.TryFormat(summary, buffer, out _);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            OrderSummaryFormatter.TryFormat(summary, buffer, out _);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void Csv_builder_writes_header_and_all_rows()
    {
        var items = new[] { Summary(0), Summary(1), Summary(2) };

        var csv = new OrderSummaryCsvBuilder().Build(items);

        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, lines.Length);
        Assert.Equal("id,customer,status,total,createdAt", lines[0]);
        Assert.StartsWith(items[0].Id.ToString(), lines[1], StringComparison.Ordinal);
        Assert.StartsWith(items[2].Id.ToString(), lines[3], StringComparison.Ordinal);
        Assert.EndsWith(",cust-1,Pending,100.50,2026-01-01T00:01:00.0000000+00:00", lines[2], StringComparison.Ordinal);
    }

    [Fact]
    public void Csv_builder_returns_only_header_for_empty_list()
    {
        var csv = new OrderSummaryCsvBuilder().Build(Array.Empty<OrderSummary>());

        Assert.Equal("id,customer,status,total,createdAt\n", csv);
    }

    [Fact]
    public void Csv_builder_allocates_once_for_the_result()
    {
        var items = new OrderSummary[500];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = Summary(i);
        }

        var builder = new OrderSummaryCsvBuilder();
        var warmup = builder.Build(items); // прогрев

        var before = GC.GetAllocatedBytesForCurrentThread();
        var csv = builder.Build(items);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(warmup.Length, csv.Length);

        // Итоговая строка - 2 байта на символ, плюс служебный заголовок объекта.
        var stringBytes = (long)csv.Length * sizeof(char) + 32;
        Assert.InRange(allocated, 0, stringBytes + 128);
    }
}
