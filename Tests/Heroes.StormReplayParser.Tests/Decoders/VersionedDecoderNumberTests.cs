namespace Heroes.StormReplayParser.Decoders.Tests;

[TestClass]
public class VersionedDecoderNumberTests
{
    [TestMethod]
    [DataRow(new byte[] { 0x06, 0xFE }, 254U)]
    [DataRow(new byte[] { 0x07, 0x01, 0x02, 0x03, 0x04 }, 0x01020304U)]
    [DataRow(new byte[] { 0x09, 0x08 }, 4U)]
    [DataRow(new byte[] { 0x09, 0x80, 0x01 }, 64U)]
    public void NumberAsUInt32Test(byte[] bytes, uint expected)
    {
        VersionedDecoder decoder = Decode(bytes);

        Assert.AreEqual(expected, decoder.GetValueAsUInt32());
        CollectionAssert.AreEqual(bytes[1..], decoder.Value);

        // the value still has to be correct after the bytes were requested
        Assert.AreEqual(expected, decoder.GetValueAsUInt32());
        Assert.IsNull(decoder.ArrayData);
        Assert.IsNull(decoder.Structure);
        Assert.IsNull(decoder.OptionalData);
        Assert.IsNull(decoder.ChoiceData);
        Assert.IsNull(decoder.BitLength);
    }

    [TestMethod]
    public void UInt64Test()
    {
        VersionedDecoder decoder = Decode([0x08, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08]);

        Assert.AreEqual(0x0102030405060708L, decoder.GetValueAsInt64());
        CollectionAssert.AreEqual(new byte[] { 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08 }, decoder.Value);
    }

    [TestMethod]
    [DataRow(8)]
    [DataRow(9)]
    [DataRow(10)]
    public void LargeVIntTest(int length)
    {
        // only the highest bit of the last byte is not set
        byte[] value = [.. Enumerable.Repeat((byte)0x80, length - 1), 0x01];

        VersionedDecoder decoder = Decode([0x09, .. value]);

        Assert.AreEqual(BinaryPrimitivesExtensions.ReadVIntLittleEndian(value), decoder.GetValueAsInt64());
        Assert.AreEqual(1L << (6 + (7 * (length - 2))), decoder.GetValueAsInt64());
        Assert.AreEqual(decoder.GetValueAsInt64().ToString(), decoder.ToString());
        Assert.AreEqual(decoder.GetValueAsInt64().ToString(), decoder.ToJson());
        CollectionAssert.AreEqual(value, decoder.Value);
        Assert.ThrowsExactly<ArithmeticException>(() => decoder.GetValueAsUInt32());
    }

    [TestMethod]
    public void ChoiceTest()
    {
        VersionedDecoder decoder = Decode([0x03, 0x04, 0x06, 0x07]);

        Assert.AreEqual(2U, decoder.GetValueAsUInt32());
        CollectionAssert.AreEqual(new byte[] { 0x04 }, decoder.Value);
        Assert.AreEqual(7U, decoder.ChoiceData!.GetValueAsUInt32());
        Assert.IsNull(decoder.OptionalData);
    }

    private static VersionedDecoder Decode(byte[] bytes)
    {
        BitReader bitReader = new(bytes, EndianType.BigEndian);

        return new VersionedDecoder(ref bitReader);
    }
}
