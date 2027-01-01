using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     Devmode's short hunts to test a gamemode with: five minutes at most, on a handful of short levels that are easy to
///     take, ATH All Test always first. Like after any cheat, they stay out of the history.
/// </summary>
public static class TestHunts
{
	private const int _mostMs = 5 * 60 * 1000;

	private const int _mostPenaltyMs = 60 * 1000;

	private const string _firstLevel = "23082024-214620293-Hi Im Yolo-808071182772-12";

	/// <summary>The levels Timo took on the first attempt and with room to spare, or that drive themselves.</summary>
	private static readonly string[] _levels =
	[
		_firstLevel,
		"08092022-143733377-Ploddip-093190608429-8",
		"Qpvo-ecy_0CGMrg_[eHto] Shattersmith",
		"MHJ_SEHRv0SWcv1_[eHto] Shattersmith",
		"MemVMNvc00OdZsr_[eHto] Shattersmith",
		"ESV1DSFSPE6QhSn_[eHto] Shattersmith",
		"06042022-194933377-roan.claiborn-491193530657-47",
		"03042022-115744171-Myles Person-893463797686-28",
		"08072023-152843747-jmwgamer-104702624034-142",
		"09032024-181229183-[ZMS] Metalted-357857877922-781"
	];

	private static readonly Random _random = new();

	/// <summary>The gamemodes with a test hunt, each with its button. The multiplayer ones open private lobbies.</summary>
	public static IReadOnlyList<(string Label, UiIcon Icon, string Gamemode)> Gamemodes { get; } =
	[
		("Author Time Hunt", UiIcon.Play, "normal"), ("Survival", UiIcon.Hourglass, "survival"),
		("Roguelike", UiIcon.Heart, "roguelike"), ("Sightreading", UiIcon.Stopwatch, "sightreading"),
		("Community Medal Hunt", UiIcon.People, "community-closed"), ("Free4All", UiIcon.People, "free4all-closed"),
		("Test Duel", UiIcon.People, "duel"), ("Roguelike Duel", UiIcon.Heart, "roguelike-duel")
	];

	/// <summary>Turns the test levels on and starts the gamemode with a short clock, the way Play does.</summary>
	public static void Start(string gamemode)
	{
		ModServices services = Plugin.Instance.Services;

		Developer.TestLevels = true;
		services.CloseMenus();
		services.Gamemodes.Pick(services.Gamemodes.Resolve(gamemode));
		Shorten(services.Gamemodes.Setup);
		LimitAttempts(services.Gamemodes.Setup);
		Logger.LogInfo($"TestHunts: Starting a test hunt of {gamemode}.");
		PlayPage.Start();
	}

	/// <summary>
	///     The test levels as GTR knows them, ATH All Test first and the others in random order, without the ones
	///     <paramref name="heldBack" />. Once the hunt had them all they come again.
	/// </summary>
	public static List<LevelItem> Order(IReadOnlyCollection<LevelItem> known, ICollection<string> heldBack)
	{
		List<LevelItem> fresh = known.Where(level => !heldBack.Contains(level.FileUid)).ToList();

		return (fresh.Count == 0 ? known : fresh).OrderBy(level => level.FileUid != _firstLevel).ThenBy(_ => _random.Next())
			.ToList();
	}

	public static IEnumerable<string> LevelUids()
	{
		return _levels;
	}

	/// <summary>Never longer than five minutes, with skips cheap enough that every warning of the clock still comes.</summary>
	public static void Shorten(RunSettings settings)
	{
		settings.DurationMs = Math.Min(settings.DurationMs, _mostMs);
		settings.PenaltyTimeMs = Math.Min(settings.PenaltyTimeMs, _mostPenaltyMs);
	}

	private static void LimitAttempts(RunSettings settings)
	{
		if (Developer.TestAttempts == 0)
		{
			return;
		}

		settings.AttemptsPerLevel = Developer.TestAttempts;
	}
}
