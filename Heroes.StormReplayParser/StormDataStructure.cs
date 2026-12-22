namespace Heroes.StormReplayParser;

/// <summary>
/// A custom <see cref="List{T}"/>.
/// </summary>
/// <typeparam name="T">The type of elements in the list.</typeparam>
public class StormDataStructure<T> : List<T>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StormDataStructure{T}"/> class.
    /// </summary>
    public StormDataStructure()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StormDataStructure{T}"/> class.
    /// </summary>
    /// <param name="collection">The collection whose elements are copied to the new list.</param>
    /// <exception cref="ArgumentNullException"><paramref name="collection"/> is <see langword="null"/>.</exception>
    public StormDataStructure(IEnumerable<T> collection)
        : base(collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="StormDataStructure{T}"/> class.
    /// </summary>
    /// <param name="capacity">The number of elements that the new list can initially store.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> cannot be less than 0.</exception>
    public StormDataStructure(int capacity)
        : base(capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
    }

    /// <summary>
    /// Gets or sets the element at the specified index. If the <paramref name="index"/> is currently uninitialized, the list is extended to it
    /// and any skipped indexes are set to the default value of <typeparamref name="T"/>, so an element is always at the <paramref name="index"/> it was set at.
    /// </summary>
    /// <param name="index">The zero-based index of the element to get or set.</param>
    /// <returns>The element at the specified index.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is less than 0, or when getting, is equal to or greater than <see cref="List{T}.Count"/>.</exception>
    public new T this[int index]
    {
        get
        {
            return base[index];
        }
        set
        {
            // the fields are nearly always set in order
            if (index == Count)
            {
                Add(value);
                return;
            }

            ArgumentOutOfRangeException.ThrowIfNegative(index);

            // an optional field that was not set leaves its index empty, so the fields after it keep their positions
            while (Count < index)
                Add(default!);

            if (index == Count)
                Add(value);
            else
                base[index] = value;
        }
    }
}
