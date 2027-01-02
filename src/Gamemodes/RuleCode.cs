using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     The rules of a run as five words, like "BravePurpleShinySoapboxSprints"; a multiplayer hunt adds a sixth for its
///     lobby and level advance, and one of teams against each other a seventh for its points. Rerolls, the clock at the finish and
///     the pause
///     add one more at the end, only when they are not the defaults, and a limit of attempts the very last. Numbers
///     between the steps and rules newer than the words follow as one or two letters and a number each, like "-T47-VM2", see
///     <see cref="RuleNumbers" />. The same
///     rules always give the same code, and a code gives the rules back without a server. The playlist is not part of it.
/// </summary>
public static class RuleCode
{
	/// <summary>The first digit of every code. Raise it when the digits change; a code of another version is not read.</summary>
	private const int _version = 1;

	private const int _versions = 2;

	private const int _medals = 8;

	/// <summary>Random levels take the first 8 choices: 4 pools, each with or without repeats.</summary>
	private const int _randomChoices = 8;

	/// <summary>The random choices, then the first 3 ends of a playlist. <see cref="RuleNumbers.PlaylistEnd" /> has the others.</summary>
	private const int _levelChoices = 11;

	/// <summary>How many choices <see cref="FinishPause" /> has.</summary>
	private const int _finishPauses = 3;

	private const int _msPerMinute = 60000;

	private const int _msPerSecond = 1000;

	/// <summary>The words every code has. A multiplayer code has one more.</summary>
	private const int _singleplayerWords = 5;

	/// <summary>The words of a code for one team. Teams against each other have one more.</summary>
	private const int _lobbyHuntWords = 6;

	/// <summary>The five word lists hold 2^40 codes: 256 of each word.</summary>
	private const long _codeMask = (1L << 40) - 1;

	/// <summary>Half the code's bits, so a shift by it undoes itself.</summary>
	private const int _mixShift = 20;

	/// <summary>
	///     An odd number and its inverse modulo 2^40: they scatter rules that differ a little over unlike codes. A
	///     product may run past a long, which only drops bits above the 40 the mask keeps.
	/// </summary>
	private const long _mixFactor = 6017513;

	private const long _unmixFactor = 702151267929;

	/// <summary>
	///     The time limits, up to a day. With the time gains and free skips below, the rules still fit the five words'
	///     2^40 codes - only just: a step more anywhere needs a sixth word.
	/// </summary>
	public static readonly int[] ClockMinutes = [5, 10, 15, 20, 30, 45, 60, 90, 120, 180, 240, 360, 720, 1440];

	/// <summary>The time a medal puts back, up to a day. 0 is none.</summary>
	public static readonly int[] BonusSeconds = [0, 30, 60, 90, 120, 180, 300, 600, 1800, 3600, 86400];

	public static readonly int[] PenaltySeconds = [0, 15, 30, 60, 90, 120, 180, 240, 300, 600];

	public static readonly int[] FreeSkipCounts = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 15, 20, 30, 50, 67];

	/// <summary>The targets or levels a hunt can end after. 0 is never.</summary>
	public static readonly int[] EndCounts = [0, 1, 3, 5, 10, 15, 20, 25, 30, 50, 100];

	public static readonly int[] SnipeSeconds = [0, 10, 15, 20, 30, 45, 60, 90, 120, 180, 300];

	/// <summary>How long every level runs on a fixed timer.</summary>
	public static readonly int[] LevelMinutes = [1, 2, 3, 4, 5, 7, 10, 15, 20, 30];

	/// <summary>The most a level runs on a quota. 0 is no limit.</summary>
	public static readonly int[] QuotaMinutes = [0, 3, 5, 10, 15, 20, 30];

	public static readonly int[] QuotaPercents = [25, 50, 75, 100];

	public static readonly int[] QuotaPlayers = [1, 2, 3, 4, 5];

	/// <summary>How often a hunt may draw its first level anew. 0 is no reroll.</summary>
	public static readonly int[] RerollCounts = [0, 1, 2, 3, 4, 5, 10];

	/// <summary>How many attempts a level gives. 0 is no limit, each other one has its word in <see cref="RuleWords" />.</summary>
	public static readonly int[] AttemptCounts = [0, 1, 2, 3, 5, 10];

	/// <summary>
	///     One number at the end of a code: its letters and its digits. Two letters need the dash before them, or the first
	///     could be the end of the last word.
	/// </summary>
	private static readonly Regex _number = new(@"-(?<key>[a-zA-Z]{2})(?<value>\d+)|(?<key>[a-zA-Z])(?<value>\d+)");

	private static readonly string[][] _words =
	[
		RuleWords.Adjectives, RuleWords.Adjectives, RuleWords.Adjectives, RuleWords.Nouns, RuleWords.Verbs, RuleWords.Nouns,
		RuleWords.Verbs,
	];

	/// <summary>
	///     The codes the typed one can grow into: its whole words, then each word that starts with the letters after
	///     them. Empty when nothing is typed past the last whole word, or no word fits.
	/// </summary>
	public static List<string> Completions(string typed, int limit)
	{
		if (typed != null && typed.Any(char.IsDigit))
		{
			return [];
		}

		string letters = Letters(typed ?? "");
		string whole = "";
		int word = 0;

		while (word < _words.Length)
		{
			string next = _words[word].FirstOrDefault(candidate => letters.StartsWith(candidate, StringComparison.Ordinal));

			if (next == null)
			{
				break;
			}

			whole += Capitalized(next);
			letters = letters.Substring(next.Length);
			word++;
		}

		if (word == _words.Length || letters.Length == 0)
		{
			return [];
		}

		return _words[word]
			.Where(candidate => candidate.StartsWith(letters, StringComparison.Ordinal))
			.Take(limit)
			.Select(candidate => whole + Capitalized(candidate))
			.ToList();
	}

	public static string Of(RunSettings settings)
	{
		List<int> radices = Radices();
		List<int> digits = Digits(settings);
		long number = 0;

		for (int i = 0; i < radices.Count; i++)
		{
			number = number * radices[i] + digits[i];
		}

		return Spell(Mix(number)) + MultiplayerWords(settings) + ExtrasWord(settings) + AttemptsWord(settings) +
		       string.Concat(RuleNumbers.All.Select(number => number.CodePart(settings)));
	}

	/// <summary>
	///     The rules a code stands for, or null when it is no code of this version. Case, spaces and dashes do not
	///     matter.
	/// </summary>
	public static RunSettings Parse(string code)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			return null;
		}

		string words = _number.Replace(code, "");

		if (words.Any(char.IsDigit))
		{
			return null;
		}

		return ReadNumbers(ParseWords(Letters(words)), _number.Matches(code));
	}

	private static int AdvanceState(RunSettings settings)
	{
		switch (settings.Advance)
		{
			case LevelAdvance.SnipeWindow:
			case LevelAdvance.SnipeOrQuota:
				return 1 + Index(SnipeSeconds, settings.SnipeSeconds);
			case LevelAdvance.FixedTimer:
				return 1 + SnipeSeconds.Length + Index(LevelMinutes, settings.LevelMinutes);
			case LevelAdvance.Quota:
				return 1 + SnipeSeconds.Length + LevelMinutes.Length +
				       Index(QuotaMinutes, settings.LevelMinutes) * QuotaTargets() + QuotaTarget(settings);
			default:
				return 0;
		}
	}

	/// <summary>Manual, each snipe window, each fixed timer, then each quota with each limit.</summary>
	private static int AdvanceStates()
	{
		return 1 + SnipeSeconds.Length + LevelMinutes.Length + QuotaMinutes.Length * QuotaTargets();
	}

	/// <summary>The word for the attempts a level gives, or nothing without a limit or with a typed one.</summary>
	private static string AttemptsWord(RunSettings settings)
	{
		int choice = Array.IndexOf(AttemptCounts, settings.AttemptLimit);

		return choice <= 0 ? "" : Capitalized(RuleWords.Attempts[choice - 1]);
	}

	/// <summary>The caps a start allows: the start itself and every step above it, then no cap.</summary>
	private static int CapChoices(int start)
	{
		return ClockMinutes.Length - start + 1;
	}

	/// <summary>A cap below the start counts as the start.</summary>
	private static int CapState(int start, int capMs)
	{
		int offset = Enumerable.Range(0, start).Sum(CapChoices);

		if (capMs <= 0)
		{
			return offset + CapChoices(start) - 1;
		}

		return offset + Math.Max(0, Index(ClockMinutes, capMs / _msPerMinute) - start);
	}

	/// <summary>Every start with each cap it allows.</summary>
	private static int CapStates()
	{
		return Enumerable.Range(0, ClockMinutes.Length).Sum(CapChoices);
	}

	private static string Capitalized(string word)
	{
		return char.ToUpperInvariant(word[0]) + word.Substring(1);
	}

	private static int ClockDigit(RunSettings settings)
	{
		if (!settings.Timed)
		{
			return 0;
		}

		int rest = (settings.Overtime ? 1 : 0) * PenaltySeconds.Length +
		           Index(PenaltySeconds, settings.PenaltyTimeMs / _msPerSecond);

		rest = rest * FreeSkipCounts.Length + Index(FreeSkipCounts, settings.FreeSkips);

		return 1 + rest * StartStates() + StartState(settings);
	}

	/// <summary>No clock, or one of every clock: overtime, penalty, free skips and how it starts and gains.</summary>
	private static int ClockStates()
	{
		return 1 + 2 * PenaltySeconds.Length * FreeSkipCounts.Length * StartStates();
	}

	/// <summary>
	///     The settings as one digit per rule. What only a clock uses lives in the clock's digit, and what only random
	///     levels use is left out with a playlist, so rules that play the same give the same code.
	/// </summary>
	private static List<int> Digits(RunSettings settings)
	{
		return
		[
			_version, (int)settings.Goal,
			RunSettings.LadderIndex(settings.SkipMedal) - RunSettings.LadderIndex(settings.Goal),
			settings.TiesCount || settings.Goal == HuntMedal.AnyTime ? 1 : 0, EndChoice(settings), LevelChoice(settings),
			ClockDigit(settings),
		];
	}

	/// <summary>The count of targets and the count of levels, each 0 when it does not end the hunt.</summary>
	private static int EndChoice(RunSettings settings)
	{
		return Index(EndCounts, settings.EndTargets) * EndCounts.Length + Index(EndCounts, settings.EndLevels);
	}

	/// <summary>
	///     The rerolls, then the clock at the finish, then whether the pause is allowed. What the hunt has no use for
	///     counts as the default: only a singleplayer hunt stops at the finish, and only on random levels it rerolls.
	/// </summary>
	private static int ExtrasState(RunSettings settings)
	{
		RunSettings defaults = new();
		int rerolls = settings.RandomPlaylist && !settings.Multiplayer ? settings.Rerolls : defaults.Rerolls;
		FinishPause finish = settings.HasOthers ? defaults.FinishPause : settings.FinishPause;
		int state = Index(RerollCounts, rerolls) * _finishPauses + (int)finish;

		return state * 2 + (settings.PauseAllowed ? 0 : 1);
	}

	/// <summary>The word for the rerolls, the clock at the finish and the pause, or nothing while they are the defaults.</summary>
	private static string ExtrasWord(RunSettings settings)
	{
		int state = ExtrasState(settings);

		return state == ExtrasState(new RunSettings()) ? "" : Capitalized(RuleWords.Adverbs[state]);
	}

	/// <summary>
	///     Where the value sits among the steps, or the nearest step when it sits between them. What is on never counts
	///     as 0, which switches it off.
	/// </summary>
	private static int Index(int[] steps, int value)
	{
		int nearest = steps.OrderBy(step => step == 0 && value > 0).ThenBy(step => Math.Abs(step - value)).First();

		return Array.IndexOf(steps, nearest);
	}

	/// <summary>The word of the list the letters end with, or nothing.</summary>
	private static string LastWord(string letters, string[] words)
	{
		return words.FirstOrDefault(word => letters.EndsWith(word, StringComparison.Ordinal)) ?? "";
	}

	private static string Letters(string code)
	{
		return new string(code.Where(char.IsLetter).Select(char.ToLowerInvariant).ToArray());
	}

	private static int LevelChoice(RunSettings settings)
	{
		if (!settings.RandomPlaylist)
		{
			return _randomChoices + (settings.DrawsAfterPlaylist ? 0 : (int)settings.PlaylistEnd);
		}

		return (int)settings.Pool * 2 + (settings.RejectDuplicateLevels ? 1 : 0);
	}

	/// <summary>Scatters the number over all codes, so the Default and Classic hunts do not share four of five words.</summary>
	private static long Mix(long number)
	{
		number ^= number >> _mixShift;
		number = (number * _mixFactor) & _codeMask;
		number ^= number >> _mixShift;
		number = (number * _mixFactor) & _codeMask;

		return number ^ (number >> _mixShift);
	}

	/// <summary>
	///     The sixth word: the lobby kind, then when the lobby moves on. 85 advances for each of 3 kinds fill 255 of
	///     the 256 words - public, private, and a third kept free for the separate lobbies of a duel.
	/// </summary>
	private static int MultiplayerState(RunSettings settings)
	{
		return (int)settings.Lobby * AdvanceStates() + AdvanceState(settings);
	}

	/// <summary>The sixth word for a multiplayer hunt and the seventh for its points, else nothing.</summary>
	private static string MultiplayerWords(RunSettings settings)
	{
		if (!settings.Multiplayer)
		{
			return "";
		}

		string words = Capitalized(_words[_singleplayerWords][MultiplayerState(settings)]);

		return settings.ScoresPoints ? words + Capitalized(_words[_lobbyHuntWords][(int)settings.Points]) : words;
	}

	private static long Number(List<int> positions)
	{
		long number = 0;

		for (int i = 0; i < _singleplayerWords; i++)
		{
			number = number * _words[i].Length + positions[i];
		}

		return number;
	}

	/// <summary>The rules the words before the extras stand for, or null when they are no code of this version.</summary>
	private static RunSettings ParseRules(string letters)
	{
		List<int> positions = Split(letters, 0);

		if (positions == null)
		{
			return null;
		}

		RunSettings settings = Read(Unmix(Number(positions)));

		if (settings == null || positions.Count == _singleplayerWords)
		{
			return settings;
		}

		settings = ReadMultiplayer(settings, positions[_singleplayerWords]);

		if (settings == null || positions.Count == _lobbyHuntWords)
		{
			return settings;
		}

		return ReadPoints(settings, positions[_lobbyHuntWords]);
	}

	/// <summary>The rules the words before the attempts stand for, or null when they are no code of this version.</summary>
	private static RunSettings ParseWithExtras(string letters)
	{
		string extras = LastWord(letters, RuleWords.Adverbs);
		RunSettings settings = ParseRules(letters.Substring(0, letters.Length - extras.Length));

		if (settings == null || extras.Length == 0)
		{
			return settings;
		}

		return ReadExtras(settings, Array.IndexOf(RuleWords.Adverbs, extras));
	}

	/// <summary>The rules the words of a code stand for, or null when they are no code of this version.</summary>
	private static RunSettings ParseWords(string letters)
	{
		string attempts = LastWord(letters, RuleWords.Attempts);
		RunSettings settings = ParseWithExtras(letters.Substring(0, letters.Length - attempts.Length));

		if (settings == null)
		{
			return null;
		}

		settings.AttemptsPerLevel = AttemptCounts[Array.IndexOf(RuleWords.Attempts, attempts) + 1];

		return settings;
	}

	private static int QuotaTarget(RunSettings settings)
	{
		if (settings.QuotaPlayers > 0)
		{
			return QuotaPercents.Length + Index(QuotaPlayers, settings.QuotaPlayers);
		}

		return Index(QuotaPercents, settings.QuotaPercent);
	}

	/// <summary>A quota counts a share of the lobby or a number of players.</summary>
	private static int QuotaTargets()
	{
		return QuotaPercents.Length + QuotaPlayers.Length;
	}

	/// <summary>How many values each digit has, the version first.</summary>
	private static List<int> Radices()
	{
		return [_versions, _medals, _medals, 2, EndCounts.Length * EndCounts.Length, _levelChoices, ClockStates()];
	}

	private static RunSettings Read(long number)
	{
		List<int> radices = Radices();
		int[] digits = new int[radices.Count];

		for (int i = radices.Count - 1; i >= 0; i--)
		{
			digits[i] = (int)(number % radices[i]);
			number /= radices[i];
		}

		if (number != 0 || digits[0] != _version)
		{
			return null;
		}

		return Settings(digits);
	}

	private static void ReadAdvance(RunSettings settings, int state)
	{
		settings.Advance = LevelAdvance.Manual;

		if (state == 0)
		{
			return;
		}

		int rest = state - 1;

		if (rest < SnipeSeconds.Length)
		{
			settings.Advance = LevelAdvance.SnipeWindow;
			settings.SnipeSeconds = SnipeSeconds[rest];
			return;
		}

		rest -= SnipeSeconds.Length;

		if (rest < LevelMinutes.Length)
		{
			settings.Advance = LevelAdvance.FixedTimer;
			settings.LevelMinutes = LevelMinutes[rest];
			return;
		}

		rest -= LevelMinutes.Length;
		settings.Advance = LevelAdvance.Quota;
		settings.LevelMinutes = QuotaMinutes[rest / QuotaTargets()];
		ReadQuotaTarget(settings, rest % QuotaTargets());
	}

	private static void ReadCap(RunSettings settings, int cap)
	{
		int start = 0;

		while (cap >= CapChoices(start))
		{
			cap -= CapChoices(start);
			start++;
		}

		settings.DurationMs = ClockMinutes[start] * _msPerMinute;
		settings.ClockCapMs = cap == CapChoices(start) - 1 ? 0 : ClockMinutes[start + cap] * _msPerMinute;
	}

	/// <summary>Without a clock, everything a clock uses is off.</summary>
	private static void ReadClock(RunSettings settings, int digit)
	{
		settings.Overtime = false;
		settings.FreeSkips = 0;

		if (digit == 0)
		{
			return;
		}

		int rest = (digit - 1) / StartStates();

		ReadStart(settings, (digit - 1) % StartStates());
		settings.FreeSkips = FreeSkipCounts[rest % FreeSkipCounts.Length];
		rest /= FreeSkipCounts.Length;
		settings.PenaltyTimeMs = PenaltySeconds[rest % PenaltySeconds.Length] * _msPerSecond;
		settings.Overtime = rest / PenaltySeconds.Length == 1;
	}

	private static void ReadEnd(RunSettings settings, int choice)
	{
		settings.EndTargets = EndCounts[choice / EndCounts.Length];
		settings.EndLevels = EndCounts[choice % EndCounts.Length];
	}

	/// <summary>The rules with the extras word's rerolls, clock at the finish and pause, or null for a word past them.</summary>
	private static RunSettings ReadExtras(RunSettings settings, int state)
	{
		if (state >= RerollCounts.Length * _finishPauses * 2)
		{
			return null;
		}

		settings.PauseAllowed = state % 2 == 0;
		settings.FinishPause = (FinishPause)(state / 2 % _finishPauses);
		settings.Rerolls = RerollCounts[state / 2 / _finishPauses];

		return settings;
	}

	private static void ReadLevels(RunSettings settings, int choice)
	{
		if (choice >= _randomChoices)
		{
			settings.RandomPlaylist = false;
			settings.RejectDuplicateLevels = false;
			settings.PlaylistEnd = (PlaylistEnd)(choice - _randomChoices);
			return;
		}

		settings.Pool = (LevelPool)(choice / 2);
		settings.RejectDuplicateLevels = choice % 2 == 1;
	}

	/// <summary>The rules with the sixth word's lobby and level advance, or null for a lobby kind there is none of yet.</summary>
	private static RunSettings ReadMultiplayer(RunSettings settings, int state)
	{
		int lobby = state / AdvanceStates();

		if (!Enum.IsDefined(typeof(LobbyKind), lobby))
		{
			return null;
		}

		settings.Multiplayer = true;
		settings.Lobby = (LobbyKind)lobby;
		ReadAdvance(settings, state % AdvanceStates());

		return settings;
	}

	private static bool ReadNumber(RunSettings settings, Match typed)
	{
		string key = typed.Groups["key"].Value.ToUpperInvariant();
		RuleNumber number = RuleNumbers.All.FirstOrDefault(known => known.Key == key);

		return number != null && int.TryParse(typed.Groups["value"].Value, out int value) && number.Take(settings, value);
	}

	/// <summary>The rules with every number at the end of the code in them, or null for a number there is none of.</summary>
	private static RunSettings ReadNumbers(RunSettings settings, MatchCollection numbers)
	{
		if (settings == null)
		{
			return null;
		}

		return numbers.All(number => ReadNumber(settings, number)) ? settings : null;
	}

	/// <summary>
	///     The rules with the seventh word's points, or null for a point table there is none of. Every player hunts for
	///     themselves, unless a number at the end says how many teams there are or how many players one takes.
	/// </summary>
	private static RunSettings ReadPoints(RunSettings settings, int points)
	{
		if (!Enum.IsDefined(typeof(PointTable), points))
		{
			return null;
		}

		settings.Teams = 0;
		settings.TeamSize = 1;
		settings.Points = (PointTable)points;

		return settings;
	}

	private static void ReadQuotaTarget(RunSettings settings, int target)
	{
		if (target < QuotaPercents.Length)
		{
			settings.QuotaPlayers = 0;
			settings.QuotaPercent = QuotaPercents[target];
			return;
		}

		settings.QuotaPlayers = QuotaPlayers[target - QuotaPercents.Length];
	}

	private static void ReadStart(RunSettings settings, int state)
	{
		if (state < ClockMinutes.Length)
		{
			settings.DurationMs = ClockMinutes[state] * _msPerMinute;
			return;
		}

		int gain = (state - ClockMinutes.Length) / CapStates();

		settings.BonusMedal = (HuntMedal)(gain % _medals);
		settings.TargetBonusMs = BonusSeconds[gain / _medals + 1] * _msPerSecond;
		ReadCap(settings, (state - ClockMinutes.Length) % CapStates());
	}

	private static RunSettings Settings(int[] digits)
	{
		HuntMedal goal = (HuntMedal)digits[1];
		RunSettings settings = new() { Goal = goal, BonusMedal = goal, SkipStep = digits[2], TiesCount = digits[3] == 1 };

		ReadEnd(settings, digits[4]);
		ReadLevels(settings, digits[5]);
		ReadClock(settings, digits[6]);

		return settings;
	}

	private static string Spell(long number)
	{
		List<string> words = [];

		for (int i = _singleplayerWords - 1; i >= 0; i--)
		{
			words.Insert(0, Capitalized(_words[i][number % _words[i].Length]));
			number /= _words[i].Length;
		}

		return string.Concat(words);
	}

	/// <summary>
	///     The position of each word in <paramref name="letters" />, from the word at <paramref name="word" /> on, or
	///     null when they are not words of a code. No word starts another of its list, so at most one fits. A code
	///     may end after its fifth or sixth word.
	/// </summary>
	private static List<int> Split(string letters, int word)
	{
		bool mayEnd = word == _singleplayerWords || word == _lobbyHuntWords;

		if (word == _words.Length || (mayEnd && letters.Length == 0))
		{
			return letters.Length == 0 ? [] : null;
		}

		int position = Array.FindIndex(_words[word], candidate => letters.StartsWith(candidate, StringComparison.Ordinal));

		if (position < 0)
		{
			return null;
		}

		List<int> rest = Split(letters.Substring(_words[word][position].Length), word + 1);

		rest?.Insert(0, position);

		return rest;
	}

	private static int StartState(RunSettings settings)
	{
		int start = Index(ClockMinutes, settings.DurationMs / _msPerMinute);
		int bonus = Index(BonusSeconds, settings.TargetBonusMs / _msPerSecond);

		if (bonus == 0)
		{
			return start;
		}

		return ClockMinutes.Length + ((bonus - 1) * _medals + (int)settings.BonusMedal) * CapStates() +
		       CapState(start, settings.ClockCapMs);
	}

	/// <summary>A start without a time gain, or a start, a gain, the medal that earns it and the cap.</summary>
	private static int StartStates()
	{
		return ClockMinutes.Length + (BonusSeconds.Length - 1) * _medals * CapStates();
	}

	private static long Unmix(long number)
	{
		number ^= number >> _mixShift;
		number = (number * _unmixFactor) & _codeMask;
		number ^= number >> _mixShift;
		number = (number * _unmixFactor) & _codeMask;

		return number ^ (number >> _mixShift);
	}
}
