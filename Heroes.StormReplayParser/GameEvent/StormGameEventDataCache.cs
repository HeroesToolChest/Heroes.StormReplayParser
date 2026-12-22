namespace Heroes.StormReplayParser.GameEvent;

/// <summary>
/// Reuses the <see cref="StormGameEventData"/> of the scalar values while parsing the game events. The same values, such as the sequences,
/// coordinates, and flags, are repeated many times, and as a <see cref="StormGameEventData"/> is immutable, the events can share them.
/// </summary>
internal sealed class StormGameEventDataCache
{
    private const int SizeInBits = 10;

    private static readonly StormGameEventData _false = new(false);
    private static readonly StormGameEventData _true = new(true);

    // a value can only be in a single slot, and replaces the value that was there
    private readonly StormGameEventData?[] _integers = new StormGameEventData?[1 << SizeInBits];
    private readonly StormGameEventData?[] _unsignedIntegers = new StormGameEventData?[1 << SizeInBits];

    public StormGameEventData Get(bool value) => value ? _true : _false;

    public StormGameEventData Get(int value)
    {
        ref StormGameEventData? slot = ref _integers[GetSlot((uint)value)];

        if (slot is not null && slot.Integer32 == value)
            return slot;

        return slot = new StormGameEventData(value);
    }

    public StormGameEventData Get(uint value)
    {
        ref StormGameEventData? slot = ref _unsignedIntegers[GetSlot(value)];

        if (slot is not null && slot.UnsignedInteger32 == value)
            return slot;

        return slot = new StormGameEventData(value);
    }

    // multiplicative hashing (2^32 / golden ratio), the upper bits are the best mixed ones
    private static uint GetSlot(uint value) => (value * 2654435769u) >> (32 - SizeInBits);
}
