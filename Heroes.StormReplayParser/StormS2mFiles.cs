namespace Heroes.StormReplayParser;

internal readonly struct StormS2mFiles
{
    public StormS2mFiles(ref BitReader bitReader)
    {
        FileType = bitReader.ReadStringFromAlignedBytes(4);

        if (Enum.TryParse(bitReader.ReadStringFromAlignedBytes(4), out StormRegion stormRegion))
            Region = stormRegion;
        else
            Region = StormRegion.Unknown;

        FileName = Convert.ToHexStringLower(bitReader.ReadAlignedBytes(32));
    }

    public string FileType { get; }

    public StormRegion Region { get; }

    // this is a sha256 hash of the file itself
    public string FileName { get; } = string.Empty;
}
