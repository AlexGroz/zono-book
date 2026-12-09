using Zono.Domain.Ordering;

namespace Zono.Core.Tests.Memory;

/// <summary>
/// Глава 3: наблюдаем за GC и проверяем, что ключи-значения не боксятся.
/// </summary>
public sealed class GcAndBoxingTests
{
    [Fact]
    public void Small_object_starts_in_generation_zero()
    {
        var instance = new object();

        Assert.Equal(0, GC.GetGeneration(instance));
    }

    [Fact]
    public void Array_larger_than_85k_lands_in_large_object_heap()
    {
        // LOH-порог в .NET 8 - 85 000 байт; объекты LOH сразу относятся к старшему поколению.
        var big = new byte[100_000];

        Assert.Equal(GC.MaxGeneration, GC.GetGeneration(big));
    }

    [Fact]
    public void Dictionary_lookup_with_enum_and_struct_keys_does_not_box()
    {
        var byStatus = new Dictionary<OrderStatus, int> { [OrderStatus.Pending] = 1 };
        var byId = new Dictionary<OrderId, int> { [OrderId.New()] = 1 };
        var id = byId.Keys.First();

        void Lookups()
        {
            for (var i = 0; i < 10_000; i++)
            {
                _ = byStatus[OrderStatus.Pending];
                _ = byId[id];
            }
        }

        Lookups(); // прогрев: первый вызов инициализирует внутренние структуры словаря

        var before = GC.GetAllocatedBytesForCurrentThread();
        Lookups();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }
}
