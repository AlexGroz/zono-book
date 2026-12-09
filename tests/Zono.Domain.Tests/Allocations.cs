namespace Zono.Domain.Tests;

/// <summary>
/// Детерминированный замер аллокаций на текущем потоке.
/// Секундомер здесь не нужен: "0 байт" - это факт, а не оценка.
/// </summary>
internal static class Allocations
{
    public static long Measure(Action action)
    {
        action(); // прогрев: JIT, статические конструкторы, кэши

        var before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
