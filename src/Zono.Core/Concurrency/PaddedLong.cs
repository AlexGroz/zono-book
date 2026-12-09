using System.Runtime.InteropServices;

namespace Zono.Core.Concurrency;

/// <summary>
/// long, растянутый до размера двух кэш-линий (128 байт).
///
/// Зачем: соседние поля объекта могут попасть в одну кэш-линию (обычно 64 байта).
/// Тогда при инкременте "своего" счётчика ядро инвалидирует линию, в которой лежит
/// чужой счётчик - это false sharing, и он убивает масштабирование.
/// Паддинг гарантирует, что каждый счётчик живёт в своей линии.
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = 128)]
public struct PaddedLong
{
    [FieldOffset(0)]
    public long Value;
}
