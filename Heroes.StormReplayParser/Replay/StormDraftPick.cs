namespace Heroes.StormReplayParser.Replay;

/// <summary>
/// Contains the properties for the draft pick.
/// </summary>
public class StormDraftPick
{
    /// <summary>
    /// Gets or sets the id of the selected hero.
    /// <para>
    /// This is the <c>id</c> value of the <c>CHero</c> element in the game data.
    /// </para>
    /// </summary>
    public string HeroSelected { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the player who performed the <see cref="PickType"/>.
    /// </summary>
    public StormPlayer? Player { get; set; } = null;

    /// <summary>
    /// Gets or sets the the team who performed the <see cref="PickType"/>.
    /// </summary>
    public StormTeam Team
    {
        get
        {
            if (Player is null)
                return field;
            else
                return Player.Team;
        }
        set;
    }

    /// <summary>
    /// Gets or sets the type of pick.
    /// </summary>
    public StormDraftPickType PickType { get; set; }

    /// <inheritdoc/>
    public override string ToString()
    {
        if (Player is not null)
        {
            if (PickType == StormDraftPickType.Swapped)
                return $"Player: {Player.Name} - {PickType} to {HeroSelected}";
            else
                return $"Player: {Player.Name} - {PickType} {HeroSelected}";
        }
        else
        {
            return $"Team: {Team} - {PickType} {HeroSelected}";
        }
    }
}
