namespace AuthorTimeHunting.Gamemodes;

/// <summary>The setup as it was at one point: its rules and the preset they started from.</summary>
public class SetupStep
{
	public SetupStep(Gamemode preset, RunSettings rules)
	{
		Preset = preset;
		Rules = rules;
	}

	public Gamemode Preset { get; }

	public RunSettings Rules { get; }

	public bool Same(SetupStep other)
	{
		return Preset == other.Preset && Rules.ShufflePlaylist == other.Rules.ShufflePlaylist
		                              && Rules.SameRules(other.Rules);
	}
}
