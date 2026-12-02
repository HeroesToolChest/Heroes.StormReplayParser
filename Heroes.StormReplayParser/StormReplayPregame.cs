namespace Heroes.StormReplayParser;

/// <content>
/// Contains the properties and methods for the battle lobby.
/// Used to obtain data from the loading screen part of the match.
/// </content>
public partial class StormReplayPregame
{
    /// <summary>
    /// Gets or sets the replay build.
    /// </summary>
    public int ReplayBuild { get; set; } = 9999999;

    /// <summary>
    /// Gets or sets the random value.
    /// </summary>
    public long RandomValue { get; set; }

    /// <summary>
    /// Gets or sets the game mode.
    /// </summary>
    public StormGameMode GameMode { get; set; } = StormGameMode.Unknown;

    /// <summary>
    /// Gets or sets the team size of the selected game type.
    /// </summary>
    public string TeamSize { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the map link, which can be used to determine the map. Sandbox maps could have this set to their respective non-sandbox map link.
    /// </summary>
    public string? MapLink { get; set; }

    /// <summary>
    /// Gets or sets the map id name. Not all maps have this set. Sandbox maps could have this set to their respective non-sandbox map id.
    /// </summary>
    public string? MapId { get; set; }

    /// <summary>
    /// Gets or sets the map title name (always in enUS).
    /// </summary>
    public string? MapTitle { get; set; }

    /// <summary>
    /// Gets or sets the Battle.net document id of the map. Together with <see cref="MapDocumentRegion"/>, this identifies the map without the Battle.net cache.
    /// <para>
    /// It stays the same across builds, but the same map has a different document id in each region, and PTR document ids are not stable.
    /// </para>
    /// </summary>
    public int? MapDocumentId { get; set; }

    /// <summary>
    /// Gets or sets the region of the map's Battle.net document, from the map's cache handle.
    /// </summary>
    public StormRegion MapDocumentRegion { get; set; } = StormRegion.Unknown;

    /// <summary>
    /// Gets or sets the speed the game was played at.
    /// </summary>
    public StormGameSpeed GameSpeed { get; set; } = StormGameSpeed.Unknown;

    /// <summary>
    /// Gets or sets the game privacy setting (appears in match history or not).
    /// </summary>
    public StormGamePrivacy GamePrivacy { get; set; } = StormGamePrivacy.Unknown;

    /// <summary>
    /// Gets or sets the ready mode. This is the player order for selecting a hero in draft.
    /// </summary>
    public StormReadyMode ReadyMode { get; set; } = StormReadyMode.Unknown;

    /// <summary>
    /// Gets or sets the lobby mode. This determines the type of draft or no draft.
    /// </summary>
    public StormLobbyMode LobbyMode { get; set; } = StormLobbyMode.Unknown;

    /// <summary>
    /// Gets or sets the ban mode.
    /// </summary>
    public StormBanMode BanMode { get; set; } = StormBanMode.Unknown;

    /// <summary>
    /// Gets or sets the first draft team.
    /// </summary>
    public StormFirstDraftTeam FirstDraftTeam { get; set; } = StormFirstDraftTeam.Unknown;

    /// <summary>
    /// Gets a collection of disabled heroes as attributeIds.
    /// </summary>
    public IReadOnlyCollection<string> DisabledHeroes => DisabledHeroAttributeIdList.AsReadOnly();

    /// <summary>
    /// Gets or sets the owner of this replay.
    /// </summary>
    public PregameStormPlayer? Owner { get; set; } = null;

    /// <summary>
    /// Gets a collection of playing players (no observers, has AI).
    /// </summary>
    public IEnumerable<PregameStormPlayer> StormPlayers => ClientListByWorkingSetSlotID.Where(PlayersFunc());

    /// <summary>
    /// Gets a collection of players (no AI, has observers).
    /// </summary>
    public IEnumerable<PregameStormPlayer> StormPlayersWithObservers => ClientListByWorkingSetSlotID.Where(PlayersWithObserversFunc());

    /// <summary>
    /// Gets a collection of observer players.
    /// </summary>
    public IEnumerable<PregameStormPlayer> StormObservers => ClientListByWorkingSetSlotID.Where(ObserversFunc());

    /// <summary>
    /// Gets the total number of playing players (no observers, has AI).
    /// </summary>
    public int PlayersCount => ClientListByWorkingSetSlotID.Count(PlayersFunc());

    /// <summary>
    /// Gets the total number of playing players in the game (no AI, has observers).
    /// </summary>
    public int PlayersWithObserversCount => ClientListByWorkingSetSlotID.Count(PlayersWithObserversFunc());

    /// <summary>
    /// Gets the total number of observers in the game.
    /// </summary>
    public int PlayersObserversCount => ClientListByWorkingSetSlotID.Count(ObserversFunc());

    /// <summary>
    /// Gets the region of this replay.
    /// </summary>
    public StormRegion Region
    {
        get
        {
            PregameStormPlayer? player = StormPlayersWithObservers.FirstOrDefault();
            if (player is not null && player.ToonHandle is not null)
                return player.ToonHandle.StormRegion;
            else
                return StormRegion.Unknown;
        }
    }

    /// <summary>
    /// Gets the set of license ids. This is all of the collection items of a build.
    /// <para>
    /// This requires <see cref="ParsePregameOptions.ShouldParseLicenseCatalog"/>, or a license id catalog passed to the <c>Parse</c> methods of <see cref="StormReplayPregame"/>. Otherwise, this will be <see langword="null"/>.
    /// </para>
    /// <para>
    /// This is the same for all replays of the same build.
    /// </para>
    /// </summary>
    public IReadOnlySet<long>? LicenseIdCatalog { get; internal set; }

    /// <summary>
    /// Gets or sets a value indicating whether the battle lobby data was parsed successfully.
    /// </summary>
    public bool IsBattleLobbyPlayerInfoParsed { get; set; }

    /// <summary>
    /// Gets the list of all players connected to the game, using 'm_workingSetSlotId' as index.
    /// <para>Contains AI. No observers.</para>
    /// </summary>
    internal PregameStormPlayer[] ClientListByWorkingSetSlotID { get; private set; } = new PregameStormPlayer[16];

    internal string?[][] TeamHeroAttributeIdBans { get; private set; } = [[null, null, null], [null, null, null]];

    internal StormBanChooserType[] TeamBanChooserTypes { get; private set; } = [StormBanChooserType.Unknown, StormBanChooserType.Unknown];

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal List<string> DisabledHeroAttributeIdList { get; private set; } = [];

    /// <summary>
    /// Gets a collection of a team's bans (as attribute ids).
    /// </summary>
    /// <param name="stormTeam">The <see cref="StormTeam"/> to obtain the bans for.</param>
    /// <returns>A collection of hero bans as attribute ids.</returns>
    public IReadOnlyList<string?> GetTeamBans(StormTeam stormTeam)
    {
        if (!(stormTeam == StormTeam.Blue || stormTeam == StormTeam.Red))
            return [];

        return TeamHeroAttributeIdBans[(int)stormTeam].AsReadOnly();
    }

    /// <summary>
    /// Gets how a team's ban chooser is determined.
    /// <para>In ranked games it is the player with the highest MMR, which is currently not known.</para>
    /// <para>For custom games, it is the specific player chosen to select the bans.</para>
    /// </summary>
    /// <param name="stormTeam">The <see cref="StormTeam"/> to obtain the ban chooser type for.</param>
    /// <returns>A <see cref="StormBanChooserType"/>.</returns>
    public StormBanChooserType GetTeamBanChooserType(StormTeam stormTeam)
    {
        if (!(stormTeam == StormTeam.Blue || stormTeam == StormTeam.Red))
            return StormBanChooserType.Unknown;

        return TeamBanChooserTypes[(int)stormTeam];
    }

    private static Func<PregameStormPlayer, bool> PlayersFunc() => x => x?.PlayerType != PlayerType.Observer && (x?.PlayerSlotType == PlayerSlotType.Human || x?.PlayerSlotType == PlayerSlotType.Computer);

    private static Func<PregameStormPlayer, bool> PlayersWithObserversFunc() => x => x?.PlayerSlotType == PlayerSlotType.Human;

    private static Func<PregameStormPlayer, bool> ObserversFunc() => x => x?.PlayerType == PlayerType.Observer && x.PlayerSlotType == PlayerSlotType.Human;
}
