namespace Heroes.StormReplayParser.Player;

/// <summary>
/// Contains the properties for an ability command that a player issued, from the <c>m_abil</c> of a <see cref="GameEvent.StormGameEventType.SCmdEvent"/>.
/// </summary>
public class AbilityCommand
{
    /// <summary>
    /// Gets or sets the index of the ability.
    /// <para>
    /// This is not an id. The game gives each ability link an index while it loads the game data, so the same index can be a different ability in a different build.
    /// </para>
    /// </summary>
    public int AbilLink { get; set; }

    /// <summary>
    /// Gets or sets the index of the command of the ability.
    /// <para>
    /// It is the position of the command in the list of commands of the ability's class, so its meaning depends on the ability.
    /// Most abilities only have one command, <c>Execute</c>, so the index is usually <c>0</c>.
    /// Abilities with more than one command use the other indexes, such as a toggled ability's on and off, or the start and end of aiming an ability that is cast when its key is released.
    /// </para>
    /// </summary>
    public int AbilCmdIndex { get; set; }

    /// <summary>
    /// Gets or sets the time when the command was issued.
    /// </summary>
    public TimeSpan Timestamp { get; set; }

    /// <inheritdoc/>
    public override string ToString()
    {
        return $"[{Timestamp}] {AbilLink} - {AbilCmdIndex}";
    }
}
