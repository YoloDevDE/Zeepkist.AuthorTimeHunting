using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     Every preset the mod knows in the groups of its cards, the main one first, the one picked on the Play page and
///     the setup the player made from it. Deliberately not persisted.
/// </summary>
public class GamemodeRegistry
{
	private const string _customId = "custom";

	private const int _hourMs = 3600000;

	private const int _fiveMinutesMs = 300000;

	private readonly List<GamemodeGroup> _groups = BuildGroups();

	/// <summary>Every preset of every group, in the order of the cards, the private lobbies' behind their group's.</summary>
	private readonly List<Gamemode> _presets;

	public GamemodeRegistry()
	{
		_presets = _groups.SelectMany(group => group.Variants.Concat(group.PrivateVariants)).ToList();
		Pick(_presets[0]);
	}

	public IReadOnlyList<Gamemode> All => _presets;

	/// <summary>The sections of the Play page: Author Time Hunting first, the main one.</summary>
	public IReadOnlyList<GamemodeGroup> Groups => _groups;

	/// <summary>The preset picked last. The <see cref="Setup" /> started from it, and may since have moved away.</summary>
	public Gamemode Selected { get; private set; }

	/// <summary>The rules of <see cref="Selected" />, which a reset in the setup goes back to.</summary>
	public RunSettings PresetRules { get; private set; }

	/// <summary>The rules the next run starts with, as the Play page has set them.</summary>
	public RunSettings Setup { get; private set; }

	/// <summary>
	///     The code of these rules. A preset's spells its name, like "AuthorTimeHuntClassic" or "Unbeaten"; any other
	///     setup gets five random words.
	/// </summary>
	public string CodeOf(RunSettings settings)
	{
		Gamemode preset = Recognize(settings);

		return preset == null ? RuleCode.Of(settings) : PresetCode(preset);
	}

	/// <summary>The mode the next run starts as: the preset it plays like, or a custom one from the picked preset.</summary>
	public Gamemode Current()
	{
		return Named(Selected, Setup);
	}

	/// <summary>The mode a run starts with now, on the setup itself: a preset's own rules have no playlist.</summary>
	public Gamemode ForRun()
	{
		Gamemode mode = Current();

		return new Gamemode(mode.Id, mode.DisplayName, mode.Variant, mode.CardText, mode.Tagline, mode.Icon, Setup.Copy());
	}

	public GamemodeGroup GroupOf(Gamemode preset)
	{
		return _groups.First(group => group.Variants.Contains(preset) || group.PrivateVariants.Contains(preset));
	}

	/// <summary>The same preset in a lobby of this kind. A hunt of your own and a duel have only the one.</summary>
	public Gamemode InLobby(Gamemode preset, LobbyKind lobby)
	{
		GamemodeGroup group = GroupOf(preset);

		if (group.PrivateVariants.Count == 0)
		{
			return preset;
		}

		int index = Math.Max(group.Variants.ToList().IndexOf(preset), group.PrivateVariants.ToList().IndexOf(preset));

		return lobby == LobbyKind.Private ? group.PrivateVariants[index] : group.Variants[index];
	}

	/// <summary>The rules a code stands for, a preset's name or five words, or null when it is neither.</summary>
	public RunSettings ParseCode(string code)
	{
		Gamemode preset = _presets.FirstOrDefault(mode => SameLetters(PresetCode(mode), code));

		return preset == null ? RuleCode.Parse(code) : preset.CreateSettings();
	}

	/// <summary>Picks a preset and puts its rules into the setup. The playlist and the multiplayer rules stay.</summary>
	public void Pick(Gamemode preset)
	{
		RunSettings settings = preset.CreateSettings();

		if (Setup != null)
		{
			KeepSetupChoices(settings);
		}

		Select(preset);
		Setup = settings;
	}

	/// <summary>The preset codes that start with what was typed, up to <paramref name="limit" />.</summary>
	public List<string> PresetCompletions(string typed, int limit)
	{
		string letters = Letters(typed);

		if (letters.Length == 0)
		{
			return [];
		}

		return _presets.Select(PresetCode)
			.Where(code => Letters(code).StartsWith(letters, StringComparison.Ordinal))
			.Where(code => Letters(code) != letters)
			.Take(limit)
			.ToList();
	}

	/// <summary>The preset that plays by these rules, or null when none does.</summary>
	public Gamemode Recognize(RunSettings settings)
	{
		string code = RuleCode.Of(settings);

		return _presets.FirstOrDefault(preset => RuleCode.Of(preset.CreateSettings()) == code);
	}

	/// <summary>
	///     The mode a run with <paramref name="settings" /> was started as, from the id it was saved under. A custom
	///     run keeps the name of the preset it came from. Null for an id no preset has.
	/// </summary>
	public Gamemode Resolve(string id, RunSettings settings)
	{
		Gamemode preset = Resolve(id);

		return preset == null ? null : Named(preset, settings);
	}

	/// <summary>
	///     The preset with this id, or null. A custom id gives the preset it came from; the bare "custom" of runs
	///     saved before the presets came from Normal.
	/// </summary>
	public Gamemode Resolve(string id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return null;
		}

		string trimmed = id.Trim();

		if (string.Equals(trimmed, _customId, StringComparison.OrdinalIgnoreCase))
		{
			return _presets[0];
		}

		return _presets.FirstOrDefault(mode => IdMatches(mode, trimmed) || CustomIdMatches(mode, trimmed));
	}

	/// <summary>Puts an earlier setup back. The playlist picked since then stays.</summary>
	public void Restore(SetupStep step)
	{
		RunSettings rules = step.Rules.Copy();

		rules.Playlist = Setup.Playlist;
		rules.PlaylistName = Setup.PlaylistName;
		Select(step.Preset);
		Setup = rules;
	}

	/// <summary>
	///     Puts rules read from a code into the setup. The playlist stays, and a preset with the same rules becomes the
	///     picked one.
	/// </summary>
	public void Use(RunSettings rules)
	{
		KeepSetupChoices(rules);
		Setup = rules;
		Select(Recognize(rules) ?? Selected);
	}

	private static GamemodeGroup AuthorTimeHunting()
	{
		Gamemode normal = new(
			"normal",
			"Author Time Hunt",
			"Default",
			"Collect as many **author medals|author** as you can before the clock runs out.",
			"Overtime when the clock runs out.",
			UiIcon.None,
			Hunt(HuntMedal.Author, LevelPool.Any)
		);
		Gamemode classic = new(
			"classic",
			"Classic",
			"Classic",
			"The hunt as it always was.\n-# When the clock hits zero, it is over.",
			"Zero is zero.",
			UiIcon.None,
			new RunSettings { DurationMs = _hourMs, PenaltyTimeMs = _fiveMinutesMs, Overtime = false }
		);
		Gamemode survival = new(
			"survival",
			"Survival",
			"Survival",
			"Every **author time** buys you more time.\n-# Keep the clock alive as long as you can.",
			"15 minutes. Every AT buys more.",
			UiIcon.None,
			new RunSettings
			{
				DurationMs = 900000,
				PenaltyTimeMs = 120000,
				TargetBonusMs = 180000,
				ClockCapMs = 900000,
				FreeSkips = 0,
				Overtime = false,
			}
		);

		return new GamemodeGroup(
			"author-time-hunt",
			"Author Time Hunting",
			"The hunt the mod is named for: random workshop levels against the clock, and every author time you beat " +
			"counts. Three ways to play it, and any other medal as the target.",
			"AuthorTimeHunt",
			[normal, classic, survival]
		);
	}

	private static List<GamemodeGroup> BuildGroups()
	{
		return [AuthorTimeHunting(), Special(), Other(), MedalHunts(), CommunityHunts(), Duels()];
	}

	/// <summary>The default's rules for the whole lobby.</summary>
	private static RunSettings CommunityHunt(int teams, int teamSize, LobbyKind lobby)
	{
		RunSettings settings = Hunt(HuntMedal.Author, LevelPool.Any);
		settings.Multiplayer = true;
		settings.Teams = teams;
		settings.TeamSize = teamSize;
		settings.Lobby = lobby;

		return settings;
	}

	/// <summary>The multiplayer hunts on the default's rules, each in a public and a private lobby.</summary>
	private static GamemodeGroup CommunityHunts()
	{
		return new GamemodeGroup(
			"community-hunts",
			"Community Hunts",
			"Hunt together or against each other in one lobby. The card of each gamemode sets who can join.",
			"",
			[
				CommunityMedalHunt("community", "CommunityMedalHunt", LobbyKind.Public),
				CommunityQuotaHunt("community-quota", "CommunityQuotaHunt", LobbyKind.Public),
				Free4All("free4all", "Free4All", LobbyKind.Public),
			]
		)
		{
			Multiplayer = true,
			PrivateVariants =
			[
				CommunityMedalHunt("community-closed", "CommunityMedalHuntClosed", LobbyKind.Private),
				CommunityQuotaHunt("community-quota-closed", "CommunityQuotaHuntClosed", LobbyKind.Private),
				Free4All("free4all-closed", "Free4AllClosed", LobbyKind.Private),
			],
		};
	}

	private static Gamemode CommunityMedalHunt(string id, string code, LobbyKind lobby)
	{
		return new Gamemode(
			id,
			"Community Medal Hunt",
			code,
			"The whole lobby hunts as one team: one **author medal|author** takes the level for everyone, and the end hands out " +
			"titles.\n-# It runs in the lobby you host, or opens one. Only you need the mod.",
			"The whole lobby as one team.",
			UiIcon.People,
			CommunityHunt(1, 0, lobby)
		);
	}

	/// <summary>The same as one team, but a level ends early once a quarter of the lobby has it, three players at least.</summary>
	private static Gamemode CommunityQuotaHunt(string id, string code, LobbyKind lobby)
	{
		RunSettings settings = CommunityHunt(1, 0, lobby);
		settings.Advance = LevelAdvance.SnipeOrQuota;
		settings.QuotaPercent = 25;
		settings.QuotaLeast = 3;

		return new Gamemode(
			id,
			"Community Quota Hunt",
			code,
			"The whole lobby hunts as one team. The first **author medal|author** starts the **snipe window**, and the level " +
			"ends early once enough players have it.\n-# It runs in the lobby you host, or opens one. Only you need the mod.",
			"Snipe or quota, whichever comes first.",
			UiIcon.People,
			settings
		);
	}

	private static bool CustomIdMatches(Gamemode mode, string id)
	{
		return string.Equals($"{_customId}-{mode.Id}", id, StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>Everyone hunts the same levels alone, in a lobby of their own.</summary>
	private static GamemodeGroup Duels()
	{
		RunSettings settings = Hunt(HuntMedal.Author, LevelPool.Any);
		settings.Duel = true;
		settings.DurationMs = 900000;
		settings.PenaltyTimeMs = 0;
		settings.EndTargets = 5;
		settings.Lives = 3;
		settings.Rerolls = 0;

		return new GamemodeGroup(
			"duels",
			"Multi Lobby",
			"Everyone in a lobby of their own, on the same levels, with the other one's progress always in view." +
			"\n-# Both of you need this version of ATH",
			"",
			[
				new Gamemode(
					"duel",
					"Test Duel",
					"TestDuel",
					"One against one: the first to **5** **author medals|author** wins, or who has more after **15 min|time**. " +
					"You have **3** lives, and a skip costs one, never time. Take the medal and the next level comes by " +
					"itself. The clock runs on at the finish.\n-# Everyone with ATH in the lobby you host is invited, and you " +
					"start with who is ready. Outside a lobby ATH opens a private one.",
					"First to 5, on the same levels.",
					UiIcon.People,
					settings
				),
				new Gamemode(
					"roguelike-duel",
					"Roguelike Duel",
					"RoguelikeDuel",
					"Roguelike against someone: **3** lives, **5 min|time** per level, first to **5** **author medals|author**. Take " +
					"a level and throw a **bad card** at your opponent. Who is behind throws the worst ones, and gets a good card " +
					"for a lost level.\n-# Same levels for both, each in a lobby of your own.",
					"Lives, and cards against each other.",
					UiIcon.Heart,
					RoguelikeDuel()
				),
			]
		) { Multiplayer = true };
	}

	private static Gamemode Free4All(string id, string code, LobbyKind lobby)
	{
		return new Gamemode(
			id,
			"Free4All",
			code,
			"Every player for themselves: the **author medals|author** of a level score by their times, **10** points for the fastest, " +
			"and the most points win.\n-# It runs in the lobby you host, or opens one. Only you need the mod.",
			"Every player for themselves.",
			UiIcon.People,
			CommunityHunt(0, 1, lobby)
		);
	}

	/// <summary>
	///     The hour every hunt but Classic, Survival, Sightreading and Playlist Run plays: overtime, one free skip, five minutes a
	///     skip.
	/// </summary>
	private static RunSettings Hunt(HuntMedal goal, LevelPool pool)
	{
		return new RunSettings
		{
			DurationMs = _hourMs,
			PenaltyTimeMs = _fiveMinutesMs,
			Goal = goal,
			BonusMedal = goal,
			Pool = pool,
		};
	}

	private static bool IdMatches(Gamemode mode, string id)
	{
		return string.Equals(mode.Id, id, StringComparison.OrdinalIgnoreCase);
	}

	private static string Letters(string code)
	{
		return new string(code.Where(char.IsLetter).Select(char.ToLowerInvariant).ToArray());
	}

	/// <summary>
	///     The Author Time Hunt after another medal. AT is here too, although it plays like the default. A hunt with another
	///     target under Quick Edit is one of these, so they keep their ids and codes.
	/// </summary>
	private static GamemodeGroup MedalHunts()
	{
		return new GamemodeGroup(
			"medal-hunt",
			"Legacy",
			"The hunts after another medal, as they used to be. You do not need them anymore: change the **Target** under " +
			"the Author Time Hunt and it plays the same.",
			"MedalHunt",
			[
				new Gamemode(
					"world-record",
					"World Record",
					"WorldRecord",
					"Beat the **world record** on random levels.\n-# The hardest hunt there is.",
					"Beat the world record.",
					UiIcon.None,
					Hunt(HuntMedal.WorldRecord, LevelPool.Beaten)
				),
				new Gamemode(
					"apex",
					"Apex",
					"Apex",
					"Beat the **apex medal** on random levels.\n-# The top medal, past the expert medal.",
					"Beat the apex medal.",
					UiIcon.None,
					Hunt(HuntMedal.Apex, LevelPool.Beaten)
				),
				new Gamemode(
					"expert",
					"Expert",
					"Expert",
					"Beat the **expert medal** on random levels.\n-# A step past the author time.",
					"Beat the expert medal.",
					UiIcon.None,
					Hunt(HuntMedal.Expert, LevelPool.Beaten)
				),
				new Gamemode(
					"author",
					"Author Time",
					"AuthorTime",
					"Beat the **author time** on random levels.\n-# The Author Time Hunt as its default plays it.",
					"Beat the author time.",
					UiIcon.None,
					Hunt(HuntMedal.Author, LevelPool.Any)
				),
				new Gamemode(
					"gold",
					"Gold",
					"Gold",
					"Take **gold** on random levels.\n-# **Silver** makes a skip free.",
					"Take gold.",
					UiIcon.None,
					Hunt(HuntMedal.Gold, LevelPool.Any)
				),
				new Gamemode(
					"silver",
					"Silver",
					"Silver",
					"Take **silver** on random levels.\n-# **Bronze** makes a skip free.",
					"Take silver.",
					UiIcon.None,
					Hunt(HuntMedal.Silver, LevelPool.Any)
				),
				new Gamemode(
					"bronze",
					"Bronze",
					"Bronze",
					"Take **bronze** on random levels.\n-# A warm-up, or a level tour.",
					"Take bronze.",
					UiIcon.None,
					Hunt(HuntMedal.Bronze, LevelPool.Any)
				),
			]
		);
	}

	private static GamemodeGroup Other()
	{
		return new GamemodeGroup(
			"other",
			"Other",
			"Hunts on a playlist of your own instead of random levels.",
			"",
			[
				new Gamemode(
					"casual",
					"Playlist Hunt",
					"PlaylistRun",
					"Grind the **author times|author** of a playlist you picked.\n-# No clock unless you want one.",
					"Your playlist, no clock.",
					UiIcon.None,
					new RunSettings { RandomPlaylist = false, RejectDuplicateLevels = false }
				),
			]
		);
	}

	/// <summary>No clock for the hunt but one for every level, nothing under the target saves a life, and cards after each level.</summary>
	private static RunSettings Roguelike()
	{
		return new RunSettings { SkipStep = 0, MinutesPerLevel = 5, Lives = 3, Cards = true };
	}

	private static RunSettings RoguelikeDuel()
	{
		RunSettings settings = Roguelike();

		settings.Duel = true;
		settings.EndTargets = 5;
		settings.Rerolls = 0;

		return settings;
	}

	private static bool SameLetters(string code, string typed)
	{
		return Letters(code) == Letters(typed ?? "");
	}

	/// <summary>One attempt a level, any finish is a Consolation Skip, and nothing but loading stops the clock.</summary>
	private static RunSettings Sightreading()
	{
		return new RunSettings
		{
			DurationMs = _hourMs,
			PenaltyTimeMs = 60000,
			PenaltyExtra = PenaltyExtra.MedalTime,
			FreeSkips = 0,
			SkipStep = RunSettings.LadderIndex(HuntMedal.AnyTime) - RunSettings.LadderIndex(HuntMedal.Author),
			AttemptsPerLevel = 1,
			PauseAllowed = false,
			FinishPause = FinishPause.Never,
		};
	}

	private static GamemodeGroup Special()
	{
		return new GamemodeGroup(
			"special",
			"Special",
			"Hunts with a twist: lives, one attempt per level, author times nobody has beaten yet, or levels nobody has a " +
			"record on at all.",
			"",
			[
				new Gamemode(
					"roguelike",
					"Roguelike",
					"Roguelike",
					"**3** lives and **5 min|time** for every **author time**. Every **3** levels you pick a card: a good " +
					"one if you took most of them, else a bad one.\n-# How far do you get?",
					"3 lives, 5 minutes per level, and cards.",
					UiIcon.Heart,
					Roguelike()
				),
				new Gamemode(
					"sightreading",
					"Sightreading",
					"Sightreading",
					"Beat the **author time** at first sight: **one attempt** per level, no practice, then the next one comes." +
					"\n-# Any finish moves you on for free, but only the author time counts.",
					"One attempt per level.",
					UiIcon.None,
					Sightreading()
				),
				new Gamemode(
					"unbeaten",
					"Unbeaten ATs",
					"Unbeaten",
					"**Author times|author** nobody has beaten yet.\n-# Be the first.",
					"Author times nobody has beaten.",
					UiIcon.None,
					Hunt(HuntMedal.Author, LevelPool.Unbeaten)
				),
				new Gamemode(
					"uncharted",
					"Uncharted Territory",
					"Uncharted",
					"Levels with no records at all. No replays, no ghosts, just you and the **author time**." +
					"\n-# Warning: some are challenge levels, some are simply impossible.",
					"Levels with no records at all.",
					UiIcon.None,
					Hunt(HuntMedal.Author, LevelPool.NoRecords)
				),
			]
		);
	}

	/// <summary>What the setup keeps when new rules come in: the playlist and its order, which no code holds.</summary>
	private void KeepSetupChoices(RunSettings settings)
	{
		settings.Playlist = Setup.Playlist;
		settings.PlaylistName = Setup.PlaylistName;
		settings.ShufflePlaylist = Setup.ShufflePlaylist;
	}

	/// <summary>The preset itself while its rules hold, so AT stays AT although the default plays the same.</summary>
	private Gamemode Named(Gamemode preset, RunSettings settings)
	{
		if (preset.CreateSettings().SameRules(settings))
		{
			return preset;
		}

		Gamemode recognized = Recognize(settings);

		if (recognized != null)
		{
			return recognized;
		}

		return new Gamemode(
			$"{_customId}-{preset.Id}",
			$"Custom (from {preset.DisplayName})",
			"Custom",
			$"Your own rules, starting from {preset.DisplayName}.",
			"Your rules.",
			UiIcon.Sliders,
			settings
		);
	}

	private string PresetCode(Gamemode preset)
	{
		return GroupOf(preset).CodePrefix + preset.Variant;
	}

	private void Select(Gamemode preset)
	{
		Selected = preset;
		PresetRules = preset.CreateSettings();
	}
}
