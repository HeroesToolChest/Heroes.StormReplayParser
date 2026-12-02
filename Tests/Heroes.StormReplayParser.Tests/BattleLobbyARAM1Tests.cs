namespace Heroes.StormReplayParser.Tests;

[TestClass]
public class BattleLobbyARAM1Tests
{
    private readonly string _replaysFolder = "BattleLobbys";
    private readonly string _replayFile = "replay.server.ARAM1_89754.battlelobby";
    private readonly StormReplayPregame _stormReplay;
    private readonly StormReplayPregameParseStatus _result;

    public BattleLobbyARAM1Tests()
    {
        StormReplayPregameResult result = StormReplayPregame.Parse(File.OpenRead(Path.Combine(_replaysFolder, _replayFile)));
        _stormReplay = result.ReplayBattleLobby;
        _result = result.Status;
    }

    [TestMethod]
    public void ParseStatusTest()
    {
        Assert.AreEqual(StormReplayPregameParseStatus.Success, _result);
    }

    [TestMethod]
    public void PlayerCountTest()
    {
        Assert.AreEqual(10, _stormReplay.PlayersWithObserversCount);
        Assert.AreEqual(10, _stormReplay.PlayersCount);
    }

    [TestMethod]
    public void GamePropertiesTest()
    {
        Assert.AreEqual(StormBanMode.NotUsingBans, _stormReplay.BanMode);
        Assert.AreEqual(StormFirstDraftTeam.CoinToss, _stormReplay.FirstDraftTeam);
        Assert.AreEqual(StormGameMode.ARAM, _stormReplay.GameMode);
        Assert.AreEqual(StormGamePrivacy.Normal, _stormReplay.GamePrivacy);
        Assert.AreEqual(StormGameSpeed.Faster, _stormReplay.GameSpeed);
        Assert.AreEqual(StormLobbyMode.Standard, _stormReplay.LobbyMode);
        Assert.AreEqual(2002111530, _stormReplay.RandomValue);
        Assert.AreEqual(StormReadyMode.FCFS, _stormReplay.ReadyMode);
        Assert.AreEqual(StormRegion.US, _stormReplay.Region);
        Assert.AreEqual(89754, _stormReplay.ReplayBuild);
    }

    [TestMethod]
    public void MapDocumentTest()
    {
        Assert.AreEqual(272097, _stormReplay.MapDocumentId);
        Assert.AreEqual(StormRegion.US, _stormReplay.MapDocumentRegion);
    }

    [TestMethod]
    public void PlayerTest()
    {
        PregameStormPlayer player4 = _stormReplay.StormPlayers.ToList()[4];

        Assert.StartsWith("Blimphead316", player4.BattleTagName);
        Assert.AreEqual(PlayerType.Human, player4.PlayerType);
        Assert.AreEqual(PlayerSlotType.Human, player4.PlayerSlotType);
        Assert.AreEqual(739, player4.AccountLevel);
        Assert.IsFalse(player4.HasActiveBoost);
        Assert.IsFalse(player4.IsBlizzardStaff);
        Assert.IsFalse(player4.IsSilenced);
        Assert.IsFalse(player4.IsVoiceSilenced);
        Assert.AreEqual("Blimphead316", player4.Name);
        Assert.IsNull(player4.PartyValue);
        Assert.AreEqual(ComputerDifficulty.Beginner, player4.ComputerDifficulty);

        PregameStormPlayer player8 = _stormReplay.StormPlayers.ToList()[8];
        Assert.IsTrue(player8.HasActiveBoost);
        Assert.IsFalse(player8.IsBlizzardStaff);
        Assert.IsFalse(player8.IsSilenced);
        Assert.IsFalse(player8.IsVoiceSilenced);
    }

    [TestMethod]
    public void PlayerHero()
    {
        PregamePlayerHero hero4 = _stormReplay.StormPlayers.ToList()[4]!.PlayerHero!;

        Assert.AreEqual("Ragn", hero4!.HeroAttributeId);
        Assert.AreEqual(1, hero4.HeroLevel);
        Assert.IsNull(hero4.HeroMasteryRingTier);
    }

    [TestMethod]
    public void PlayerLoadout()
    {
        PregamePlayerLoadout loadout4 = _stormReplay.StormPlayers.ToList()[4]!.PlayerLoadout!;

        Assert.AreEqual(string.Empty, loadout4.AnnouncerPackAttributeId);
        Assert.AreEqual(string.Empty, loadout4.BannerAttributeId);
        Assert.AreEqual("Rand", loadout4.MountAndMountTintAttributeId);
        Assert.AreEqual("Rand", loadout4.SkinAndSkinTintAttributeId);
        Assert.AreEqual(string.Empty, loadout4.SprayAttributeId);
        Assert.AreEqual(string.Empty, loadout4.VoiceLineAttributeId);
        Assert.AreEqual(string.Empty, loadout4.AnnouncerPackAttributeId);
    }

    [TestMethod]
    public void PlayerToon()
    {
        ToonHandle toon4 = _stormReplay.StormPlayers.ToList()[4]!.ToonHandle!;

        Assert.StartsWith("12519", toon4.Id.ToString());
        Assert.AreEqual(1214607983, toon4.ProgramId);
        Assert.AreEqual(1, toon4.Realm);
        Assert.AreEqual(1, toon4.Region);
        Assert.AreEqual(StormRegion.US, toon4.StormRegion);
        Assert.StartsWith("T:5705", toon4.ShortcutId);
        Assert.EndsWith("#989", toon4.ShortcutId);
    }

    [TestMethod]
    public void HeroBans()
    {
        var blueBans = _stormReplay.GetTeamBans(StormTeam.Blue);

        Assert.AreEqual(string.Empty, blueBans[0]);
        Assert.AreEqual(string.Empty, blueBans[1]);
        Assert.AreEqual(string.Empty, blueBans[2]);

        var redBans = _stormReplay.GetTeamBans(StormTeam.Red);

        Assert.AreEqual(string.Empty, redBans[0]);
        Assert.AreEqual(string.Empty, redBans[1]);
        Assert.AreEqual(string.Empty, redBans[2]);
    }

    [TestMethod]
    public void BanChooserTest()
    {
        Assert.AreEqual(StormBanChooserType.None, _stormReplay.GetTeamBanChooserType(StormTeam.Blue));
        Assert.AreEqual(StormBanChooserType.None, _stormReplay.GetTeamBanChooserType(StormTeam.Red));
        Assert.AreEqual(StormBanChooserType.Unknown, _stormReplay.GetTeamBanChooserType(StormTeam.Observer));
        Assert.DoesNotContain(x => x.IsBanChooser, _stormReplay.StormPlayers);
    }

    [TestMethod]
    public void ReplayOwnerTest()
    {
        List<PregameStormPlayer> players = [.. _stormReplay.StormPlayers];

        Assert.IsTrue(players[8].IsReplayOwner);
        Assert.StartsWith("Edimus", players[8].BattleTagName);
        Assert.ContainsSingle(x => x.IsReplayOwner, players);
    }

    [TestMethod]
    public void PlayerHeroMasteryTiersTest()
    {
        List<PregameStormPlayer> players = [.. _stormReplay.StormPlayers];
        PregameStormPlayer player4 = players[4];

        Assert.AreEqual(19, player4.HeroMasteryTiersCount);
        Assert.AreEqual("Abat", player4.HeroMasteryTiers[0].HeroAttributeId);
        Assert.AreEqual(1, player4.HeroMasteryTiers[0].TierLevel);
        Assert.AreEqual("Zaga", player4.HeroMasteryTiers[^1].HeroAttributeId);
        Assert.AreEqual(1, player4.HeroMasteryTiers[^1].TierLevel);

        Assert.AreEqual(0, players[0].HeroMasteryTiersCount);
        Assert.AreEqual(2, players[7].HeroMasteryTiersCount);
    }
}
