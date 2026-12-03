namespace Heroes.StormReplayParser.Player;

/// <summary>
/// Contains the properties for a player.
/// </summary>
public class StormPlayer
{
    private Func<int, ScoreResult>? _scoreResult;
    private int? _player;

    /// <summary>
    /// Gets or sets the player's name.
    /// <para>See <see cref="BattleTagName"/> for full battletag name.</para>
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the player's toon handle.
    /// </summary>
    public ToonHandle? ToonHandle { get; set; } = null;

    /// <summary>
    /// Gets or sets the player's control type.
    /// </summary>
    public PlayerType PlayerType { get; set; } = PlayerType.Unknown;

    /// <summary>
    /// Gets or sets the player's hero information.
    /// </summary>
    public PlayerHero? PlayerHero { get; set; } = null;

    /// <summary>
    /// Gets or sets the player's loadout information.
    /// </summary>
    public PlayerLoadout PlayerLoadout { get; set; } = new PlayerLoadout();

    /// <summary>
    /// Gets the player's mastery taunt tier for each hero that has at least tier 1.
    /// </summary>
    public IReadOnlyList<HeroMasteryTier> HeroMasteryTiers => [.. HeroMasteryTiersByHeroAttributeIdInternal.Values];

    /// <summary>
    /// Gets the amount of hero taunt mastery tiers.
    /// </summary>
    public int HeroMasteryTiersCount => HeroMasteryTiersByHeroAttributeIdInternal.Count;

    /// <summary>
    /// Gets or sets the player's team id.
    /// </summary>
    public StormTeam Team { get; set; } = StormTeam.Unknown;

    /// <summary>
    /// Gets or sets the player's handicap.
    /// </summary>
    public int Handicap { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the player won the game.
    /// </summary>
    public bool IsWinner { get; set; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether the player has been given the silenced penalty.
    /// </summary>
    public bool IsSilenced { get; set; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether the player has been given the voice silence penalty.
    /// </summary>
    public bool? IsVoiceSilenced { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the player is Blizzard staff.
    /// </summary>
    public bool? IsBlizzardStaff { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the player is auto select or not.
    /// </summary>
    public bool IsAutoSelect { get; set; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether the player has an active boost.
    /// </summary>
    public bool? HasActiveBoost { get; set; }

    /// <summary>
    /// Gets or sets the player's battletag which serves as the players display name.
    /// </summary>
    public string BattleTagName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the player's account level.
    /// </summary>
    public int? AccountLevel
    {
        get;
        set => field = value == 0 ? null : value;
    }

    /// <summary>
    /// Gets or sets the player's party value. Those in the same party have the same value.
    /// </summary>
    public long? PartyValue { get; set; } = null;

    /// <summary>
    /// Gets or sets a value indicating whether the player's platform is a mac.
    /// <para>
    /// This requires <see cref="ParseOptions.ShouldParseGameEvents"/>. If it is <see langword="false"/>, this will be <see langword="false"/>.
    /// </para>
    /// </summary>
    public bool IsPlatformMac { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the player is the owner of this replay.
    /// </summary>
    public bool IsReplayOwner { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the player chooses the bans for their team.
    /// <para>In ranked games, this will always be <see langword="false"/>, as it is not known who the specific player is.</para>
    /// </summary>
    public bool IsBanChooser { get; set; }

    /// <summary>
    /// Gets or sets the license of the player's selected portrait.
    /// <para>
    /// This is the <c>License</c> value of the <c>CRewardPortrait</c> element in the game data.
    /// </para>
    /// <para>
    /// This will be <see langword="null"/> if the portrait does not have a license, which are mostly progression and achievement portraits, or if the player is an observer.
    /// For these license-less portraits, the <see cref="PortraitUnlockableId"/> can be used to determine the portrait's name.
    /// </para>
    /// <para>
    /// This requires <see cref="ParseOptions.ShouldParseLicenseCatalog"/>, or a license id catalog passed to the <c>Parse</c> methods of <see cref="StormReplay"/>. Otherwise, this will be <see langword="null"/>.
    /// </para>
    /// </summary>
    public long? PortraitLicenseId { get; set; }

    /// <summary>
    /// Gets or sets the Battle.net unlockable id of the player's selected portrait.
    /// <para>
    /// This is the <c>m_unlockableId</c> of an entry in the <c>PORT</c> unlockable file (.unlk) of the Battle.net cache.
    /// The portrait's name is in a string table file (.s2ql), at the <c>&lt;e&gt;</c> element whose id is the entry's <c>m_name.m_id</c>.
    /// </para>
    /// </summary>
    public long? PortraitUnlockableId { get; set; }

    /// <summary>
    /// Gets or sets the Battle.net unlockable id of the player's selected portrait border, such as the Basic border or the Storm border.
    /// <para>
    /// This is the <c>m_unlockableId</c> of an entry in the <c>POVT</c> unlockable file (.unlk) of the Battle.net cache.
    /// The portrait's name is in a string table file (.s2ql), at the <c>&lt;e&gt;</c> element whose id is the entry's <c>m_name.m_id</c>.
    /// </para>
    /// </summary>
    public long? PortraitBorderUnlockableId { get; set; }

    /// <summary>
    /// Gets or sets the computer player difficulty.
    /// </summary>
    public ComputerDifficulty ComputerDifficulty { get; set; } = ComputerDifficulty.Unknown;

    /// <summary>
    /// Gets the player's score result.
    /// <para>
    /// This requires <see cref="ParseOptions.ShouldParseTrackerEvents"/>. If it is <see langword="false"/>, this will be <see langword="null"/>.
    /// </para>
    /// </summary>
    public ScoreResult? ScoreResult => _scoreResult?.Invoke(_player!.Value) ?? null;

    /// <summary>
    /// Gets the match awards earned.
    /// <para>
    /// This requires <see cref="ParseOptions.ShouldParseTrackerEvents"/>. If it is <see langword="false"/>, this will be <see langword="null"/>.
    /// </para>
    /// </summary>
    public IReadOnlyList<MatchAwardType>? MatchAwards => ScoreResult?.MatchAwards.ToList();

    /// <summary>
    /// Gets the player's selected talents.
    /// <para>
    /// This requires <see cref="ParseOptions.ShouldParseTrackerEvents"/> or <see cref="ParseOptions.ShouldParseGameEvents"/>, which each set different properties of the talents.
    /// If both are <see langword="false"/>, this will be empty.
    /// </para>
    /// </summary>
    public IReadOnlyList<HeroTalent> Talents => TalentsInternal.AsReadOnly();

    /// <summary>
    /// Gets the player's times when they left and rejoined the game.
    /// <para>
    /// This requires <see cref="ParseOptions.ShouldParseGameEvents"/>. If it is <see langword="false"/>, this will be empty.
    /// </para>
    /// </summary>
    public IReadOnlyList<PlayerDisconnect> PlayerDisconnects => PlayerDisconnectsInternal.AsReadOnly();

    /// <summary>
    /// Gets the ability commands that the player issued, in the order they were issued.
    /// <para>
    /// These are from the <see cref="GameEvent.StormGameEventType.SCmdEvent"/> game events that have an ability, so commands without one (e.g. moving) are not included.
    /// The sender of the command is the player, so it is also the ability of a unit the player controls that is not their hero (e.g. a vehicle).
    /// Computer players do not issue them.
    /// </para>
    /// <para>
    /// This requires <see cref="ParseOptions.ShouldParseGameEvents"/>, but not <see cref="ParseOptions.ShouldKeepGameEvents"/>. If it is <see langword="false"/>, this will be empty.
    /// </para>
    /// </summary>
    public IReadOnlyList<AbilityCommand> AbilityCommands => AbilityCommandsInternal.AsReadOnly();

    /// <summary>
    /// Gets the amount of match awards.
    /// <para>
    /// This requires <see cref="ParseOptions.ShouldParseTrackerEvents"/>. If it is <see langword="false"/>, this will be <see langword="null"/>.
    /// </para>
    /// </summary>
    public int? MatchAwardsCount => ScoreResult?.MatchAwards.Count;

    /// <summary>
    /// Gets a collection of the player's license ids. The license ids are the <c>License</c> values of the <c>CReward</c> type entries in the game data.
    /// <para>
    /// A license is for a hero, skin, mount, announcer, or other content. These are not only the player's owned content, but also the free-to-play
    /// heroes (including the ones that require an account level the player has not yet reached).
    /// </para>
    /// <para>
    /// This requires <see cref="ParseOptions.ShouldParseLicenseCatalog"/>, or a license id catalog passed to the <c>Parse</c> methods of <see cref="StormReplay"/>. Otherwise, this will be empty.
    /// </para>
    /// </summary>
    public IReadOnlyList<long> LicenseIds => LicenseIdsInternal.AsReadOnly();

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal Dictionary<string, HeroMasteryTier> HeroMasteryTiersByHeroAttributeIdInternal { get; set; } = new(StringComparer.Ordinal);

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal List<HeroTalent> TalentsInternal { get; set; } = new(7);

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal List<PlayerDisconnect> PlayerDisconnectsInternal { get; set; } = [];

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal List<AbilityCommand> AbilityCommandsInternal { get; set; } = [];

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal int TalentSetCount { get; set; } = 0;

    internal TimeSpan LastCameraUpdateEvent { get; set; }

    internal uint? WorkingSetSlotId { get; set; }

    // from replay.initData, m_rewards, the reward tag values followed by the Battle.net unlockable id of each of the player's licenses
    internal uint[] RewardHashes { get; set; } = [];

    // from replay.server.battlelobby, license ids
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal List<long> LicenseIdsInternal { get; set; } = [];

    internal int? RewardTagsCount { get; set; }

    /// <inheritdoc/>
    public override string ToString()
    {
        if (PlayerHero is not null)
            return $"[{Name}-{PlayerHero}]-{PlayerType}-{ToonHandle}";
        else
            return $"[{Name}-{PlayerType}-{ToonHandle}";
    }

    internal void SetScoreResult(int player, Func<int, ScoreResult> scoreResult)
    {
        _player = player;
        _scoreResult = scoreResult;
    }
}
