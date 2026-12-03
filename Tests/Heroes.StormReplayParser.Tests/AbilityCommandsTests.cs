namespace Heroes.StormReplayParser.Tests;

[TestClass]
public class AbilityCommandsTests
{
    private readonly string _replaysFolder = "Replays";

    [TestMethod]
    [DataRow("TowersofDoom1_39445.StormR")]
    [DataRow("VolskayaFoundry1_77548.StormR")]
    [DataRow("AIBraxisHoldout1_90670.StormR")]
    [DataRow("WarheadJunctionDisconnectingPlayer1_91418.StormR")]
    [DataRow("SilverCity2_98348.StormR")]
    public void AbilityCommandsAreTheCmdEventsWithAnAbilityTest(string replayFile)
    {
        StormReplay replay = StormReplay.Parse(Path.Combine(_replaysFolder, replayFile)).Replay;

        List<StormGameEvent> cmdEventsWithAbil = replay.GameEvents
            .Where(x => x.GameEventType == StormGameEventType.SCmdEvent && x.Data!.Structure![1] is not null)
            .ToList();

        Assert.IsNotEmpty(cmdEventsWithAbil);

        foreach (StormPlayer player in replay.StormPlayersWithObservers)
        {
            List<string> expected = cmdEventsWithAbil
                .Where(x => ReferenceEquals(x.MessageSender, player))
                .Select(x =>
                {
                    StormDataStructure<StormGameEventData> abil = x.Data!.Structure![1].Structure!;

                    return $"{x.Timestamp} {abil[0].UnsignedInteger32} {abil[1].UnsignedInteger32}";
                })
                .ToList();

            Assert.AreSequenceEqual(expected, player.AbilityCommands.Select(x => $"{x.Timestamp} {x.AbilLink} {x.AbilCmdIndex}").ToList());
        }

        // every command with an ability is from a player
        Assert.HasCount(cmdEventsWithAbil.Count, replay.StormPlayersWithObservers.SelectMany(x => x.AbilityCommands));
    }

    [TestMethod]
    public void AbilityCommandsValuesTest()
    {
        StormReplay replay = StormReplay.Parse(Path.Combine(_replaysFolder, "SilverCity2_98348.StormR")).Replay;

        StormPlayer brightwing = replay.StormPlayers.Single(x => x.PlayerHero?.HeroName == "Brightwing");
        IReadOnlyList<AbilityCommand> abilityCommands = brightwing.AbilityCommands;

        Assert.HasCount(569, abilityCommands);
        Assert.AreEqual(10, abilityCommands.Select(x => x.AbilLink).Distinct().Count());

        Assert.AreEqual(271, abilityCommands[0].AbilLink);
        Assert.AreEqual(0, abilityCommands[0].AbilCmdIndex);
        Assert.AreEqual(new TimeSpan(0, 0, 1, 27, 62, 500), abilityCommands[0].Timestamp);

        Assert.AreEqual(266, abilityCommands[^1].AbilLink);
        Assert.AreEqual(0, abilityCommands[^1].AbilCmdIndex);
        Assert.AreEqual(new TimeSpan(0, 0, 25, 47, 562, 500), abilityCommands[^1].Timestamp);

        // in the order they were issued
        Assert.IsTrue(abilityCommands.Zip(abilityCommands.Skip(1)).All(x => x.First.Timestamp <= x.Second.Timestamp));
    }

    [TestMethod]
    public void AbilityCommandsComputerPlayersAreEmptyTest()
    {
        StormReplay replay = StormReplay.Parse(Path.Combine(_replaysFolder, "AIBraxisHoldout1_90670.StormR")).Replay;

        List<StormPlayer> computerPlayers = [.. replay.StormPlayers.Where(x => x.PlayerType == PlayerType.Computer)];

        Assert.IsNotEmpty(computerPlayers);
        Assert.IsTrue(computerPlayers.All(x => x.AbilityCommands.Count == 0));
        Assert.IsTrue(replay.StormPlayers.Where(x => x.PlayerType == PlayerType.Human).All(x => x.AbilityCommands.Count > 0));
    }

    [TestMethod]
    public void AbilityCommandsGameEventsNotParsedAreEmptyTest()
    {
        StormReplayResult result = StormReplay.Parse(Path.Combine(_replaysFolder, "SilverCity2_98348.StormR"), new ParseOptions()
        {
            ShouldParseGameEvents = false,
        });

        Assert.AreEqual(StormReplayParseStatus.Success, result.Status);
        Assert.IsTrue(result.Replay.StormPlayersWithObservers.All(x => x.AbilityCommands.Count == 0));
    }
}
