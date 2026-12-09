using Zono.Domain.Ordering;

namespace Zono.Core.Tests.Indexing;

/// <summary>
/// Big-O без секундомера: считаем не время, а число сравнений.
/// Такой тест детерминирован и не зависит от загрузки CI-машины.
/// </summary>
public sealed class CollectionComplexityTests
{
    private sealed class CountingOrderIdComparer : IEqualityComparer<OrderId>
    {
        public int EqualsCalls { get; private set; }

        public int HashCalls { get; private set; }

        public bool Equals(OrderId x, OrderId y)
        {
            EqualsCalls++;
            return x == y;
        }

        public int GetHashCode(OrderId obj)
        {
            HashCalls++;
            return obj.GetHashCode();
        }

        public void Reset()
        {
            EqualsCalls = 0;
            HashCalls = 0;
        }
    }

    private sealed class CountingIntComparer : IComparer<int>
    {
        public int Comparisons { get; private set; }

        public int Compare(int x, int y)
        {
            Comparisons++;
            return x.CompareTo(y);
        }
    }

    [Fact]
    public void Dictionary_lookup_does_not_depend_on_size()
    {
        const int size = 10_000;
        var comparer = new CountingOrderIdComparer();
        var dictionary = new Dictionary<OrderId, int>(size, comparer);
        for (var i = 0; i < size; i++)
        {
            dictionary.Add(new OrderId(Guid.NewGuid()), i);
        }

        var target = dictionary.Keys.First();

        comparer.Reset();
        Assert.True(dictionary.TryGetValue(target, out _));

        // Один хеш и одно-два сравнения (редкая коллизия допустима) - O(1).
        Assert.Equal(1, comparer.HashCalls);
        Assert.InRange(comparer.EqualsCalls, 1, 8);
    }

    [Fact]
    public void List_scan_does_one_comparison_per_element()
    {
        const int size = 1_000;
        var comparer = new CountingOrderIdComparer();
        var list = new List<OrderId>(size);
        for (var i = 0; i < size; i++)
        {
            list.Add(new OrderId(Guid.NewGuid()));
        }

        var target = list[^1];

        comparer.Reset();
        var foundAt = -1;
        for (var i = 0; i < list.Count; i++)
        {
            if (comparer.Equals(list[i], target))
            {
                foundAt = i;
                break;
            }
        }

        Assert.Equal(size - 1, foundAt);
        Assert.Equal(size, comparer.EqualsCalls); // O(n)
    }

    [Fact]
    public void Sorted_dictionary_insert_makes_logarithmic_number_of_comparisons()
    {
        const int size = 1_024;
        var comparer = new CountingIntComparer();
        var sorted = new SortedDictionary<int, int>(comparer);

        for (var i = 0; i < size; i++)
        {
            sorted.Add(i, i);
        }

        var perInsert = (double)comparer.Comparisons / size;
        var log2 = Math.Log2(size);

        // Красно-чёрное дерево: ~log2(n) сравнений на вставку, а не n.
        Assert.InRange(perInsert, 1, (2 * log2) + 2);
    }

    [Fact]
    public void Top_k_selection_uses_fewer_comparisons_than_full_sort()
    {
        // Отбор k самых больших через min-heap размера k: ~n * log2(k) сравнений.
        // Полная сортировка: ~n * log2(n). Данные детерминированные (LCG), тест не флейкует.
        const int n = 10_000;
        const int k = 10;

        var values = new int[n];
        var seed = 12345;
        for (var i = 0; i < n; i++)
        {
            seed = (int)(((seed * 1103515245L) + 12345) & 0x7FFFFFFF);
            values[i] = seed;
        }

        var heapComparer = new CountingIntComparer();
        var heap = new PriorityQueue<int, int>(new CountingPriorityComparer(heapComparer));
        foreach (var value in values)
        {
            if (heap.Count < k)
            {
                heap.Enqueue(value, value);
                continue;
            }

            heap.TryPeek(out _, out var minInHeap);
            if (value > minInHeap)
            {
                heap.Dequeue();
                heap.Enqueue(value, value);
            }
        }

        var sortComparer = new CountingIntComparer();
        var copy = (int[])values.Clone();
        Array.Sort(copy, sortComparer);

        Assert.Equal(k, heap.Count);
        Assert.True(
            heapComparer.Comparisons < sortComparer.Comparisons,
            $"top-{k}: {heapComparer.Comparisons} сравнений против {sortComparer.Comparisons} у полной сортировки");
    }

    private sealed class CountingPriorityComparer(CountingIntComparer inner) : IComparer<int>
    {
        public int Compare(int x, int y) => inner.Compare(x, y);
    }
}
