namespace Heroes.StormReplayParser.Tests;

[TestClass]
public class StormDataStructureTests
{
    [TestMethod]
    public void Indexer_SetInOrder_ElementsAtTheirIndexes()
    {
        StormDataStructure<string?> structure = new(3)
        {
            [0] = "a",
            [1] = "b",
            [2] = "c",
        };

        Assert.HasCount(3, structure);
        Assert.AreEqual("a", structure[0]);
        Assert.AreEqual("b", structure[1]);
        Assert.AreEqual("c", structure[2]);
    }

    [TestMethod]
    public void Indexer_SkippedIndex_IsDefaultAndLaterElementKeepsItsIndex()
    {
        // index 1 is an optional field that was not set
        StormDataStructure<string?> structure = new(3)
        {
            [0] = "a",
            [2] = "c",
        };

        Assert.HasCount(3, structure);
        Assert.AreEqual("a", structure[0]);
        Assert.IsNull(structure[1]);
        Assert.AreEqual("c", structure[2]);
    }

    [TestMethod]
    public void Indexer_SetSkippedIndexLater_ReplacesTheDefault()
    {
        StormDataStructure<string?> structure = new(3)
        {
            [2] = "c",
        };

        structure[0] = "a";

        Assert.HasCount(3, structure);
        Assert.AreEqual("a", structure[0]);
        Assert.IsNull(structure[1]);
        Assert.AreEqual("c", structure[2]);
    }

    [TestMethod]
    public void Indexer_SetExistingIndex_ReplacesTheElement()
    {
        StormDataStructure<string?> structure = new(2)
        {
            [0] = "a",
            [1] = "b",
        };

        structure[1] = "z";

        Assert.HasCount(2, structure);
        Assert.AreEqual("z", structure[1]);
    }

    [TestMethod]
    public void Indexer_SetPastCapacity_ExtendsTheList()
    {
        StormDataStructure<int> structure = new(1)
        {
            [0] = 1,
            [3] = 4,
        };

        CollectionAssert.AreEqual(new[] { 1, 0, 0, 4 }, structure);
    }

    [TestMethod]
    public void Indexer_SetNegativeIndex_ThrowsArgumentOutOfRangeException()
    {
        StormDataStructure<string?> structure = new(1);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => structure[-1] = "a");
    }

    [TestMethod]
    public void Indexer_GetUninitializedIndex_ThrowsArgumentOutOfRangeException()
    {
        StormDataStructure<string?> structure = new(3)
        {
            [0] = "a",
        };

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _ = structure[2]);
    }
}
