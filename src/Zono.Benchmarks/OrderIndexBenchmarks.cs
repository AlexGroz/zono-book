using BenchmarkDotNet.Attributes;
using Zono.Core.Indexing;
using Zono.Domain.Ordering;

namespace Zono.Benchmarks;

/// <summary>
/// Глава 2: цена выбора структуры данных. Baseline - словарь, который должен
/// оставаться O(1) при росте размера, в отличие от линейного поиска по List.
/// Запуск: dotnet run -c Release --project src/Zono.Benchmarks -- --filter *OrderIndex*
/// </summary>
[MemoryDiagnoser]
public class OrderIndexBenchmarks
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly OrderIndex _index = new();
    private readonly List<Order> _orders = new();

    private OrderId _probeId;

    [Params(1_000, 100_000)]
    public int Size { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        for (var i = 0; i < Size; i++)
        {
            var createdAt = Start.AddSeconds(i);
            var order = Order.Create(
                "cust-1",
                "RUB",
                new[] { new OrderLine("SKU-1", 1, new Money(10m, "RUB")) },
                createdAt);

            if (i % 2 == 0)
            {
                order.Confirm(createdAt);
            }

            _index.Upsert(OrderSnapshot.From(order));
            _orders.Add(order);
        }

        _probeId = _orders[Size / 2].Id;
    }

    [Benchmark(Baseline = true)]
    public bool Dictionary_lookup_by_id() => _index.TryGet(_probeId, out _);

    [Benchmark]
    public int List_linear_scan_by_id()
    {
        for (var i = 0; i < _orders.Count; i++)
        {
            if (_orders[i].Id == _probeId)
            {
                return i;
            }
        }

        return -1;
    }

    [Benchmark]
    public int By_status_count() => _index.ByStatus(OrderStatus.Confirmed).Count;

    [Benchmark]
    public int Latest_10() => _index.Latest(10).Count;
}
