using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace Heroes.StormReplayParser.Decoders;

/// <summary>
/// Contains the information for the version decoder.
/// </summary>
public class VersionedDecoder
{
    // There can be hundreds of thousands of these in a replay, so the fields are kept small.
    // The bytes of the numbers (including the tag of a choice) are in _number, with the first byte in the lowest 8 bits.
    private readonly ulong _number;
    private readonly int _bitLength;
    private readonly byte _numberLength;
    private readonly bool _isBigEndian;

    // depends on the data type: the array, structure, optional, or choice data, or the bytes of a blob, bitblob, or a requested number
    private object? _data;

    /// <summary>
    /// Initializes a new instance of the <see cref="VersionedDecoder"/> class.
    /// </summary>
    /// <param name="bitReader">The <see cref="BitReader"/> containg the bytes to read.</param>
    public VersionedDecoder(ref BitReader bitReader)
    {
        _isBigEndian = bitReader.EndianType == EndianType.BigEndian;

        DataType = bitReader.ReadAlignedByte();

        switch (DataType)
        {
            case 0x00: // array
                VersionedDecoder[] arrayData = new VersionedDecoder[bitReader.ReadVInt()];
                for (int i = 0; i < arrayData.Length; i++)
                    arrayData[i] = new VersionedDecoder(ref bitReader);

                _data = arrayData;
                break;
            case 0x01: // bitblob
                _bitLength = (int)bitReader.ReadVInt();
                _data = bitReader.ReadAlignedBytes((_bitLength + 7) / 8).ToArray();
                break;
            case 0x02: // blob
                _data = bitReader.ReadAlignedBytes((int)bitReader.ReadVInt()).ToArray();
                break;
            case 0x03: // choice
                ReadOnlySpan<byte> choiceTag = bitReader.ReadBytesForVInt();

                // the tag is the index of the choice, so it's never this large in a valid file
                if (choiceTag.Length > sizeof(ulong))
                    throw new InvalidDataException("The tag of a choice is too large.");

                _number = ToNumber(choiceTag);
                _numberLength = (byte)choiceTag.Length;
                _data = new VersionedDecoder(ref bitReader);
                break;
            case 0x04: // optional
                if (bitReader.ReadAlignedByte() != 0)
                    _data = new VersionedDecoder(ref bitReader);
                break;
            case 0x05: // struct
                int size = (int)bitReader.ReadVInt();
                List<VersionedDecoder> structure = new(size);

                for (int i = 0; i < size; i++)
                {
                    int index = (int)bitReader.ReadVInt();

                    // the field tags can skip numbers, so the skipped fields are added as null to keep each field at the index of its tag
                    while (structure.Count < index)
                        structure.Add(null!);

                    structure.Add(new VersionedDecoder(ref bitReader));
                }

                _data = structure;
                break;
            case 0x06: // u8
                _number = bitReader.ReadAlignedByte();
                _numberLength = 1;
                break;
            case 0x07: // u32
                _number = BinaryPrimitives.ReadUInt32LittleEndian(bitReader.ReadAlignedBytes(4));
                _numberLength = 4;
                break;
            case 0x08: // u64
                _number = BinaryPrimitives.ReadUInt64LittleEndian(bitReader.ReadAlignedBytes(8));
                _numberLength = 8;
                break;
            case 0x09: // vint
                ReadOnlySpan<byte> vint = bitReader.ReadBytesForVInt();

                // only the largest values (9 or 10 bytes) do not fit in the number
                if (vint.Length > sizeof(ulong))
                {
                    _data = vint.ToArray();
                    break;
                }

                _number = ToNumber(vint);
                _numberLength = (byte)vint.Length;
                break;
            default:
                throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Gets the collection containing another version decoder.
    /// </summary>
    public List<VersionedDecoder>? Structure => _data as List<VersionedDecoder>;

    /// <summary>
    /// Gets the optional data.
    /// </summary>
    public VersionedDecoder? OptionalData => DataType == 0x04 ? (VersionedDecoder?)_data : null;

    /// <summary>
    /// Gets the choice data.
    /// </summary>
    public VersionedDecoder? ChoiceData => DataType == 0x03 ? (VersionedDecoder?)_data : null;

    /// <summary>
    /// Gets the array data.
    /// </summary>
    public VersionedDecoder[]? ArrayData => _data as VersionedDecoder[];

    /// <summary>
    /// Gets the current byte value.
    /// </summary>
    public byte[]? Value => DataType switch
    {
        0x01 or 0x02 => (byte[]?)_data,
        0x03 => GetNumberBytes(),

        // only created when it's needed, as nearly all of the numbers are only read with the GetValueAs methods, or not at all
        0x06 or 0x07 or 0x08 or 0x09 => (byte[])(_data ??= GetNumberBytes()),

        _ => null,
    };

    /// <summary>
    /// Gets the current data type.
    /// </summary>
    public byte DataType { get; }

    /// <summary>
    /// Gets the number of bits for a bit array. The bits are in <see cref="Value"/>.
    /// </summary>
    public int? BitLength => DataType == 0x01 ? _bitLength : null;

    /// <summary>
    /// Gets the value in the current structure as a 32-bit unsigned integer.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="ArithmeticException"></exception>
    /// <returns></returns>
    public uint GetValueAsUInt32()
    {
        return DataType switch
        {
            0x00 => throw new InvalidOperationException("Invalid call, use ArrayData"),
            0x01 => throw new InvalidOperationException("Invalid call, use Value and BitLength"),
            0x02 => throw new InvalidOperationException("Invalid call, use GetValueAsString()"),
            0x03 => Get32UIntFromVInt(),
            0x04 => throw new InvalidOperationException("Invalid call, use OptionalData"),
            0x05 => throw new InvalidOperationException("Invalid call, use StructureByIndex"),
            0x06 => (uint)_number,
            0x07 => GetUInt32(),
            0x08 => throw new ArithmeticException("Incorrect conversion. Use Int64 method instead."),
            0x09 => Get32UIntFromVInt(),

            _ => throw new NotImplementedException(),
        };
    }

    /// <summary>
    /// Gets the value in the current structure as a 64-bit signed integer.
    /// </summary>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="ArithmeticException"></exception>
    /// <returns></returns>
    public long GetValueAsInt64()
    {
        return DataType switch
        {
            0x00 => throw new InvalidOperationException("Invalid call, use ArrayData"),
            0x01 => throw new InvalidOperationException("Invalid call, use Value and BitLength"),
            0x02 => throw new InvalidOperationException("Invalid call, use GetValueAsString()"),
            0x03 => Get64IntFromVInt(),
            0x04 => throw new InvalidOperationException("Invalid call, use OptionalData"),
            0x05 => throw new InvalidOperationException("Invalid call, use StructureByIndex"),
            0x06 => throw new ArithmeticException("Incorrect conversion. Use Int32 method instead."),
            0x07 => throw new ArithmeticException("Incorrect conversion. Use Int32 method instead."),
            0x08 => (long)GetUInt64(),
            0x09 => Get64IntFromVInt(),

            _ => throw new NotImplementedException(),
        };
    }

    /// <summary>
    /// Gets the value in the current structure as a string.
    /// </summary>
    /// <returns></returns>
    public string GetValueAsString() => Value is not null ? Encoding.UTF8.GetString(Value) : string.Empty;

    /// <inheritdoc/>
    public override string? ToString()
    {
        return DataType switch
        {
            0x00 => ArrayData is not null ? $"[{string.Join(", ", ArrayData.Select(i => i?.ToString()))}]" : null,
            0x01 => Value is not null ? $"0x{Convert.ToHexString(Value).ToLowerInvariant()}" : null,
            0x02 => Value is not null ? @$"""{Encoding.UTF8.GetString(Value)}""" : null,
            0x03 => $"Choice: Flag: {GetVInt(out _)} , Data: {ChoiceData}",
            0x04 => OptionalData?.ToString(),
            0x05 => Structure is not null ? $"{{{string.Join(", ", Structure.Select(i => i?.ToString()))}}}" : null,
            0x06 => _number.ToString(),
            0x07 => GetUInt32().ToString(),
            0x08 => GetUInt64().ToString(),
            0x09 => GetVInt(out _).ToString(),

            _ => string.Empty,
        };
    }

    /// <summary>
    /// Returns the current object as a json string.
    /// </summary>
    /// <returns>A json string.</returns>
    public string ToJson()
    {
        return DataType switch
        {
            0x00 => ArrayData is not null ? GetArrayAsJson(ArrayData) : "null",
            0x01 => Value is not null ? $"\"0x{Convert.ToHexString(Value).ToLowerInvariant()}\"" : "null",
            0x02 => Value is not null ? GetBlobAsJson(Value) : "null",
            0x03 => ChoiceData is not null ? $"{{\"choice\": {GetVInt(out _)},\"value\": {ChoiceData.ToJson()}}}" : "null",
            0x04 => OptionalData is not null ? OptionalData.ToJson() : "null",
            0x05 => Structure is not null ? GetStructureAsJson(Structure) : "null",
            0x06 => _number.ToString(),
            0x07 => GetFourBytesAsJson(GetNumberBytes(), GetUInt32()),
            0x08 => GetUInt64().ToString(),
            0x09 => GetVInt(out _).ToString(),

            _ => string.Empty,
        };
    }

    /// <summary>
    /// Moves the <paramref name="bitReader"/> past a versioned value without decoding it.
    /// </summary>
    /// <param name="bitReader">The <see cref="BitReader"/> containing the bytes to skip.</param>
    internal static void Skip(ref BitReader bitReader)
    {
        switch (bitReader.ReadAlignedByte())
        {
            case 0x00: // array
                long arrayLength = bitReader.ReadVInt();
                for (long i = 0; i < arrayLength; i++)
                    Skip(ref bitReader);
                break;
            case 0x01: // bitblob
                bitReader.ReadAlignedBytes(((int)bitReader.ReadVInt() + 7) / 8);
                break;
            case 0x02: // blob
                bitReader.ReadAlignedBytes((int)bitReader.ReadVInt());
                break;
            case 0x03: // choice
                bitReader.ReadVInt(); // choice tag
                Skip(ref bitReader);
                break;
            case 0x04: // optional
                if (bitReader.ReadAlignedByte() != 0)
                    Skip(ref bitReader);
                break;
            case 0x05: // struct
                long structureLength = bitReader.ReadVInt();
                for (long i = 0; i < structureLength; i++)
                {
                    bitReader.ReadVInt(); // field tag
                    Skip(ref bitReader);
                }

                break;
            case 0x06: // u8
                bitReader.ReadAlignedByte();
                break;
            case 0x07: // u32
                bitReader.ReadAlignedBytes(4);
                break;
            case 0x08: // u64
                bitReader.ReadAlignedBytes(8);
                break;
            case 0x09: // vint
                bitReader.ReadVInt();
                break;
            default:
                throw new NotImplementedException();
        }
    }

    // four bytes are usually a FourCC, such as "T1" (zero padded) or "enUS", but can also be a number,
    // so printable text is written along with its number, anything else is written as just the number
    private static string GetFourBytesAsJson(ReadOnlySpan<byte> value, uint number)
    {
        ReadOnlySpan<byte> text = value.Trim((byte)0);

        if (text.IsEmpty || text.ContainsAnyExceptInRange((byte)0x20, (byte)0x7E))
            return number.ToString();

        return $"{{\"text\": \"{JsonEncodedText.Encode(text, JavaScriptEncoder.UnsafeRelaxedJsonEscaping)}\",\"value\": {number}}}";
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string GetStructureAsJson(List<VersionedDecoder> structure)
    {
        StringBuilder sb = new("{");
        bool isFirst = true;

        for (int i = 0; i < structure.Count; i++)
        {
            // a field tag that is not in the structure
            if (structure[i] is null)
                continue;

            if (!isFirst)
                sb.Append(',');

            sb.Append($"\"{i}\": {structure[i].ToJson()}");
            isFirst = false;
        }

        sb.Append('}');

        return sb.ToString();
    }

    // text is written as a string, anything else (such as the cache handles in .s2mh files) is written as hex
    private static string GetBlobAsJson(byte[] value)
    {
        if (Utf8.IsValid(value))
        {
            string text = Encoding.UTF8.GetString(value);

            if (!text.Any(x => char.IsControl(x) && x is not ('\t' or '\n' or '\r')))
                return $"\"{JsonEncodedText.Encode(text, JavaScriptEncoder.UnsafeRelaxedJsonEscaping)}\"";
        }

        return $"\"0x{Convert.ToHexString(value).ToLowerInvariant()}\"";
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string GetArrayAsJson(VersionedDecoder[] arrayData)
    {
        StringBuilder sb = new("[{");

        for (int i = 0; i < arrayData.Length; i++)
        {
            sb.Append($"\"{i}\": {arrayData[i].ToJson()}");

            if (i < arrayData.Length - 1)
                sb.Append(',');
        }

        sb.Append("}]");

        return sb.ToString();
    }

    private static ulong ToNumber(ReadOnlySpan<byte> bytes)
    {
        ulong number = 0;

        for (int i = 0; i < bytes.Length; i++)
            number |= (ulong)bytes[i] << (i * 8);

        return number;
    }

    private byte[] GetNumberBytes()
    {
        byte[] bytes = new byte[_numberLength];

        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = (byte)(_number >> (i * 8));

        return bytes;
    }

    private uint GetUInt32() => _isBigEndian ? BinaryPrimitives.ReverseEndianness((uint)_number) : (uint)_number;

    private ulong GetUInt64() => _isBigEndian ? BinaryPrimitives.ReverseEndianness(_number) : _number;

    private long GetVInt(out int size)
    {
        // too large for _number
        if (_numberLength == 0)
            return BinaryPrimitivesExtensions.ReadVIntLittleEndian((byte[]?)_data, out size);

        Span<byte> bytes = stackalloc byte[sizeof(ulong)];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, _number);

        return BinaryPrimitivesExtensions.ReadVIntLittleEndian(bytes[.._numberLength], out size);
    }

    private uint Get32UIntFromVInt()
    {
        uint value = (uint)GetVInt(out int size);
        if (size > 4)
            throw new ArithmeticException($"Incorrect conversion for VInt (has byte size of {size}. Use Int64 method instead.");

        return value;
    }

    private long Get64IntFromVInt() => GetVInt(out _);
}
