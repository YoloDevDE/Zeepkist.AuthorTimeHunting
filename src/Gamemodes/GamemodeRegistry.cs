using System;
using System.Collections.Generic;
using System.Linq;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     Every mode the mod knows, the main one first, and which one the next run will use. Deliberately not persisted.
/// </summary>
public class GamemodeRegistry
{
	private readonly List<IGamemode> _modes =
	[
		new NormalGamemode(),
		new ClassicGamemode(),
		new SurvivalGamemode(),
		new CustomGamemode(),
		new CasualGamemode(),
		new UnbeatenGamemode(),
		new UnchartedGamemode(),
		new ExpertGamemode(),
		new ApexGamemode(),
		new WorldRecordGamemode()
	];

	public GamemodeRegistry()
	{
		Selected = _modes[0];
	}

	public IReadOnlyList<IGamemode> All => _modes;

	public IGamemode Selected { get; set; }

	public IGamemode Resolve(string id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return null;
		}

		return _modes.FirstOrDefault(mode => string.Equals(mode.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));
	}
}
