using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.Util;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Community;

/// <summary>
///     One server message of a Community Medal Hunt. The host writes it for everyone to read: the medal and the clock
///     big, what the team has and what a skip costs, who took the level. A client's mod reads it back from the hidden block in
///     front, which opens with <c>[ATH 3.1.0] AT 00:42.310 | 7 ATs collected | 23:05 left | Snipe 0:18 || ...</c>, and
///     counts its times on by itself. Without news only the part to read goes out, see <see cref="WriteBrief" />.
/// </summary>
public class CommunityMessage
{
	/// <summary>Opens every message, at size 0, so a client's mod can tell a Community Hunt lobby.</summary>
	public const string Tag = "[ATH " + _formatVersion + "]";

	/// <summary>The first ATH that reads this message. Raise it whenever an older one could no longer read a new message.</summary>
	private const string _formatVersion = "3.1.0";

	/// <summary>Opens the message of every ATH, whatever its version. It has to stay as it is.</summary>
	private const string _anyOpen = "<size=0%>[ATH";

	/// <summary>
	///     The block at size 0 every message opens with: the tag, the hunt as plain text, then what only a client's mod
	///     needs - the free skip medal and its time, every player's medals and firsts by Steam id, what a skip costs with
	///     the golds, penalties and free skips and the level's number, who took the level, in a hunt for points every player's points
	///     and team, and the level up next:
	///     <c>
	///         [ATH 3.1.0] ... || G 00:40.123 | 7656119...:3:1 | Penalty 300000 2 1 0 7 | 7656119... | Free4All 7656119...:18 |
	///         Playlist | Invalid | Code Quick-Fox | Progress 6 0 -300000 754000 0 | Times 1385123 18000 -1 | Lost 300000 |
	///         Next uid | name | author | 00:42.310 | - | 2808079413
	///     </c>
	/// </summary>
	private const string _hiddenOpen = "<size=0%>" + Tag;

	private const string _hiddenClose = "</size>";

	/// <summary>Opens the message of a lobby whose hunt has not started, with its rule code behind it.</summary>
	private const string _waitingOpen = _hiddenOpen + " Lobby ";

	/// <summary>Opens a chat line about the level or a message without the hidden block, unseen, so the mod can tell them.</summary>
	public const string LevelChatMark = _hiddenOpen + _hiddenClose;

	/// <summary>What a direct connection says when the host has no hunt, or none any more.</summary>
	public const string NoHunt = _hiddenOpen + " No hunt" + _hiddenClose;

	/// <summary>Ends the hunt's plain text in the hidden block, before what only a client's mod needs.</summary>
	private const string _dataEnd = " || ";

	private const string _lineBreak = "<br>";

	/// <summary>The server message centers by default, which leaves lines of different lengths all over the place.</summary>
	private const string _alignLeft = "<align=left>";

	private const string _alignEnd = "</align>";

	private const string _separator = " | ";

	/// <summary>Opens the hidden part with every player's points. It names the Free4All, the first hunt that had them.</summary>
	private const string _pointsMark = "Free4All";

	/// <summary>Opens the hidden part with every player's team, which only a hunt with teams has.</summary>
	private const string _teamsMark = "Teams ";

	/// <summary>Marks a hunt on the host's own playlist in the hidden part.</summary>
	private const string _playlistMark = "Playlist";

	/// <summary>Marks a hunt that earns no trophies in the hidden part.</summary>
	private const string _invalidMark = "Invalid";

	/// <summary>Opens the hunt's rule code in the hidden part.</summary>
	private const string _codeMark = "Code ";

	/// <summary>The mark of a level the lobby cannot vote away right now.</summary>
	private const string _votesClosedMark = "NoVotes";

	/// <summary>Opens what only a new host needs in the hidden part.</summary>
	private const string _progressMark = "Progress ";

	/// <summary>Opens the clock and the countdowns to the millisecond in the hidden part, which a client's mod counts on from.</summary>
	private const string _timesMark = "Times ";

	/// <summary>Opens the time the skips cost in the hidden part, which ATH 3.1.0 did not write.</summary>
	private const string _lostMark = "Lost ";

	/// <summary>Marks a hunt that ended because its clock ran out in the hidden part.</summary>
	private const string _timeoutMark = "Timeout";

	/// <summary>Stands for a countdown that does not run.</summary>
	private const int _noTime = -1;

	/// <summary>Opens the level up next in the hidden part, always the last thing in it, and how many parts it takes at least.</summary>
	private const string _nextMark = "Next ";

	private const int _nextParts = 5;

	/// <summary>Where a long level or author name is cut in the hidden part, which the server message has to carry too.</summary>
	private const int _longestName = 60;

	/// <summary>The hidden parts every message has, before the ones only some have.</summary>
	private const int _fixedParts = 4;

	/// <summary>How many fields the skip's cost has.</summary>
	private const int _costFields = 6;

	/// <summary>The game's own sprite sheet with its medals, which every player has. It goes up to Apex.</summary>
	private const string _medalSheet = "zeepkist2";

	/// <summary>World Record has no sprite of its own: the Apex medal, tinted red.</summary>
	private const string _worldRecordTint = "#FF3B3B";

	private const string _collectedSuffix = " collected";

	/// <summary>The medal and the clock, the line everyone looks for.</summary>
	private const string _bigSize = "<size=125%>";

	private const string _smallSize = "<size=90%>";

	private const string _sizeEnd = "</size>";

	/// <summary>Where the clock starts on the big line, so it stays put while the medal's time changes.</summary>
	private const string _clockColumn = "<pos=58%>";

	private const string _leftSuffix = " left";

	private const string _playedSuffix = " played";

	private const string _overtime = "Overtime";

	private const string _snipePrefix = "Snipe ";

	private const string _nextPrefix = "Next level in ";

	private const string _over = "Hunt over";

	private const string _overPrefix = _over + " - ";

	private const string _paused = "Paused";

	/// <summary>The game's sparkle, put over the medal before it.</summary>
	public const string Sparkle = "<pos=0><sprite=\"Zeepkist\" name=\"Sparkle\">";

	/// <summary>The version of the messages this ATH reads and writes.</summary>
	public static readonly Version FormatVersion = new(_formatVersion);

	private static readonly Version _unversioned = new(0, 0);

	private static readonly string[] _timeFormats = [@"mm\:ss\.fff", @"hh\:mm\:ss\.fff"];

	/// <summary>The colors of ATH's HUD, which stays dark over the race whatever the theme.</summary>
	private static readonly Color32 _text = Color.HudStyle.Text.Default;

	private static readonly Color32 _dim = Color.HudStyle.Text.Muted;

	private static readonly Color32 _alert = Color.HudStyle.Status.Bad;

	private static readonly Color32 _calm = Color.HudStyle.Status.Close;

	private static readonly string _header =
		$"<size=80%><b>{Tinted(Color.HudZeepkist.Medal.AuthorText, "ATH")}</b> {Tinted(_dim, "COMMUNITY MEDAL HUNT")}</size>";

	private static readonly string _dot = Tinted(_dim, " · ");

	/// <summary>Opens the first line in place of the header, which would cost the small message box a line.</summary>
	private static readonly string _brand = $"<b>{Tinted(Color.HudZeepkist.Medal.AuthorText, "ATH")}</b>  ";

	public HuntMedal Goal { get; set; }

	/// <summary>What the goal takes on the level being raced, in seconds.</summary>
	public double TargetTime { get; set; }

	/// <summary>The free skip medal and what it takes on the level, in seconds; 0 when the hunt has none.</summary>
	public HuntMedal SkipMedal { get; set; }

	public double SkipTime { get; set; }

	/// <summary>The levels the team took, shown as the goal medals it collected.</summary>
	public int TeamScore { get; set; }

	/// <summary>The lines under the hunt: who took the level, or the titles once it is over. Only drawn, never read back.</summary>
	public IReadOnlyList<string> Leaders { get; set; } = [];

	/// <summary>How many levels the hunt has started, which tells one level's messages from the next one's.</summary>
	public int LevelNumber { get; set; }

	/// <summary>Whether the hunt has a free skip medal, so the levels left with it are counted. Only drawn.</summary>
	public bool HasSkipMedal { get; set; }

	/// <summary>Whether the hunt starts with free skips, so the ones left are counted. Only drawn.</summary>
	public bool HasFreeSkips { get; set; }

	/// <summary>The free skips the team has left.</summary>
	public int FreeSkips { get; set; }

	/// <summary>How many players a quota needs with the medal before the next level; 0 without a quota. Only drawn.</summary>
	public int QuotaNeed { get; set; }

	/// <summary>Whether the hunt holds the lobby's vote skip off right now.</summary>
	public bool VotesClosed { get; set; }

	/// <summary>Every player with medals, by Steam id. The game's championship points drift from them.</summary>
	public Dictionary<ulong, int> Medals { get; set; } = new();

	/// <summary>The medals that were the first on their level, by Steam id.</summary>
	public Dictionary<ulong, int> Firsts { get; set; } = new();

	/// <summary>Teams or players hunt against each other for <see cref="Points" />, and the lobby is no team.</summary>
	public bool ScoresPoints { get; set; }

	/// <summary>The points of every player who has some, or of their team, by Steam id.</summary>
	public Dictionary<ulong, int> Points { get; set; } = new();

	/// <summary>Every player's team, by Steam id. Empty without teams.</summary>
	public Dictionary<ulong, int> Teams { get; set; } = new();

	public bool HasTeams => Teams.Count > 0;

	/// <summary>The hunt runs on the host's own playlist, not on random levels.</summary>
	public bool FixedPlaylist { get; set; }

	/// <summary>Something else than ATH added a level to the hunt: nobody earns trophies in it.</summary>
	public bool Invalid { get; set; }

	/// <summary>The code of the hunt's rules.</summary>
	public string RuleCode { get; set; }

	/// <summary>What a new host needs to run the hunt on, or null once it is over.</summary>
	public HuntProgress Progress { get; set; }

	/// <summary>The level up next, or null while the host does not know it.</summary>
	public NextLevelView Next { get; set; }

	/// <summary>The hunt's time left, also of overtime - or on a hunt without a clock the time played.</summary>
	public TimeSpan Clock { get; set; }

	/// <summary>The hunt has no clock: <see cref="Clock" /> is the time played and counts up.</summary>
	public bool CountsUp { get; set; }

	/// <summary>The clock is out, but a racer can still beat the target.</summary>
	public bool Overtime { get; set; }

	/// <summary>The snipe window's time left, or null while it is not open.</summary>
	public TimeSpan? Snipe { get; set; }

	/// <summary>The time left until the next level on a fixed timer or a quota, or null.</summary>
	public TimeSpan? NextLevel { get; set; }

	/// <summary>The host stopped the clock: every countdown stands still.</summary>
	public bool Paused { get; set; }

	/// <summary>What leaving the level would cost right now, and the penalty a skip without a free one pays.</summary>
	public SkipKind NextSkip { get; set; }

	public int PenaltyMs { get; set; }

	/// <summary>The levels the team left for free with the free skip medal, and the skips that cost the penalty.</summary>
	public int Golds { get; set; }

	public int Penalties { get; set; }

	/// <summary>What the penalty skips took off the clock so far, or null from a host whose ATH does not say.</summary>
	public int? LostMs { get; set; }

	/// <summary>Who took the level being raced, by Steam id, first one first.</summary>
	public IReadOnlyList<ulong> LevelMedalists { get; set; } = [];

	/// <summary>How the hunt ended, once it is over; null while it runs.</summary>
	public string Result { get; set; }

	public bool IsOver => Result != null;

	/// <summary>The hunt is over because its clock ran out.</summary>
	public bool RanOutOfTime { get; set; }

	/// <summary>
	///     Whether <paramref name="text" /> is a Community Hunt's message, without reading it: the game runs every
	///     server message through its word filter before it shows it, which may change what a read needs.
	/// </summary>
	public static bool IsHunt(string text)
	{
		return text != null && text.StartsWith(_hiddenOpen);
	}

	/// <summary>
	///     The oldest ATH that reads the hunt's message <paramref name="text" />, or null when it is none. ATH 3.0.1 and
	///     older did not say, which makes it 0.0.
	/// </summary>
	public static Version VersionOf(string text)
	{
		if (text == null || !text.StartsWith(_anyOpen))
		{
			return null;
		}

		int end = text.IndexOf(']');

		if (end < 0)
		{
			return null;
		}

		string version = text.Substring(_anyOpen.Length, end - _anyOpen.Length);

		return Version.TryParse(version, out Version needed) ? needed : _unversioned;
	}

	/// <summary>Whether <paramref name="text" /> is a hunt's message without the hidden block: nothing new for the mod.</summary>
	public static bool IsBrief(string text)
	{
		return text != null && text.StartsWith(LevelChatMark);
	}

	/// <summary>The message <paramref name="text" /> carries, or null when it is no Community Hunt message.</summary>
	public static CommunityMessage Read(string text)
	{
		if (text == null || !text.StartsWith(_hiddenOpen))
		{
			return null;
		}

		int hiddenEnd = text.IndexOf(_hiddenClose, StringComparison.Ordinal);

		if (hiddenEnd < 0)
		{
			return null;
		}

		string hidden = text.Substring(_hiddenOpen.Length, hiddenEnd - _hiddenOpen.Length);
		string[] sections = hidden.Split([_dataEnd], StringSplitOptions.None);

		if (sections.Length < 2)
		{
			return null;
		}

		string[] parts = Split(sections[0]);
		string[] hiddenParts = Split(sections[1]);

		try
		{
			return WithHidden(WithSkip(Parse(parts), hiddenParts[0]), hiddenParts);
		}
		catch (Exception e) when (e is FormatException or OverflowException or ArgumentException)
		{
			Logger.LogWarning($"CommunityMessage: Could not read '{text}': {e.Message}");

			return null;
		}
	}

	/// <summary>
	///     The chat line between two levels, when the server takes no server message: the level up next for everyone
	///     to read, and in front of it, hidden, the hunt as it stands and what a client's mod needs of the level.
	/// </summary>
	public string PreparingNext(NextLevelView next)
	{
		Next = next;
		string name = $"<b>{Tinted(Color.HudStyle.Text.LevelName, next.Name)}</b>";

		return
			$"{Hidden()}{_hiddenOpen} {NextData(next)}{_hiddenClose}Preparing next map: {name} {Tinted(_dim, "by " + next.Author)}";
	}

	/// <summary>The level up next from a chat line of <see cref="PreparingNext" />, or null for any other line.</summary>
	public static NextLevelView ReadPreparingNext(string chat)
	{
		string opening = $"{_hiddenOpen} {_nextMark}";
		int start = chat.IndexOf(opening, StringComparison.Ordinal);

		if (start < 0)
		{
			return null;
		}

		string data = chat.Substring(start + _hiddenOpen.Length + 1);
		int end = data.IndexOf(_hiddenClose, StringComparison.Ordinal);

		return end < 0 ? null : ReadNext(Split(data.Substring(0, end)).ToList());
	}

	/// <summary>The hunt from the hidden block of a chat line, or null for a line without one.</summary>
	public static CommunityMessage ReadChat(string chat)
	{
		int start = chat.IndexOf(_hiddenOpen + " ", StringComparison.Ordinal);

		return start < 0 ? null : Read(chat.Substring(start));
	}

	/// <summary>The message while the host's lobby gathers, before the hunt. Hidden in it are only the hunt's rules.</summary>
	public static string Waiting(string ruleCode)
	{
		string waiting = $"<b>Starting soon</b> {Tinted(_dim, "- join and get ready")}";

		return $"{_waitingOpen}{ruleCode}{_hiddenClose}{_alignLeft}{_header}{_lineBreak}{Tinted(_text, waiting)}{_alignEnd}";
	}

	/// <summary>The rule code from a message of <see cref="Waiting" />, or null for any other message.</summary>
	public static string ReadWaiting(string text)
	{
		if (text == null || !text.StartsWith(_waitingOpen))
		{
			return null;
		}

		int end = text.IndexOf(_hiddenClose, StringComparison.Ordinal);

		return end < 0 ? null : text.Substring(_waitingOpen.Length, end - _waitingOpen.Length);
	}

	/// <summary>A medal as a sprite every player's game can draw. Any Time has none.</summary>
	public static string MedalSprite(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => $"<sprite=\"{_medalSheet}\" name=\"ApexMedal\" tint=1 color={_worldRecordTint}>",
			HuntMedal.AnyTime => "",
			_ => $"<sprite=\"{_medalSheet}\" name=\"{medal}Medal\">"
		};
	}

	/// <summary>A time as the message carries it: "23:05", "1:02:00", whole seconds rounded down like the race clock.</summary>
	public static string Short(TimeSpan time)
	{
		if (time <= TimeSpan.Zero)
		{
			return "0:00";
		}

		TimeSpan whole = TimeSpan.FromSeconds(Math.Floor(time.TotalSeconds));

		return whole.TotalHours >= 1 ? whole.ToString(@"h\:mm\:ss") : whole.ToString(@"m\:ss");
	}

	public string Write()
	{
		return Hidden() + Shown();
	}

	/// <summary>The message without its hidden block, for the seconds between two pieces of news. The mark says whose it is.</summary>
	public string WriteBrief()
	{
		return LevelChatMark + Shown();
	}

	/// <summary>The hidden block on its own, which a chat line can carry too.</summary>
	public string Hidden()
	{
		return $"{_hiddenOpen} {string.Join(_separator, DataParts())}{_dataEnd}{SkipPart()}{_separator}"
		       + $"{MedalsPart()}{_separator}{CostPart()}{_separator}{string.Join(" ", LevelMedalists)}"
		       + $"{PointsPart()}{ExtrasPart()}{_hiddenClose}";
	}

	/// <summary>
	///     The message with its times standing still, but for the clock's minute: it only changes when there is something
	///     new for the hidden block. The skip's price can run with the clock, so it does not count.
	/// </summary>
	public string News()
	{
		CommunityMessage still = (CommunityMessage)MemberwiseClone();

		still.Clock = TimeSpan.FromMinutes(Math.Floor(Clock.TotalMinutes));
		still.Snipe = Snipe == null ? null : TimeSpan.Zero;
		still.NextLevel = NextLevel == null ? null : TimeSpan.Zero;
		still.PenaltyMs = 0;

		return still.Write();
	}

	/// <summary><paramref name="text" /> in <paramref name="color" />, as a TextMeshPro tag.</summary>
	public static string Tinted(Color32 color, string text)
	{
		return $"<{Color.ToHex(color)}>{text}</color>";
	}

	/// <summary>Many of a medal, the way the hunt counts them: "ATs", "WRs", "Golds".</summary>
	public static string Plural(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.Gold => "Golds",
			HuntMedal.Silver => "Silvers",
			HuntMedal.Bronze => "Bronzes",
			HuntMedal.AnyTime => "levels",
			_ => RunSettings.LabelOf(medal) + "s"
		};
	}

	/// <summary>What everyone reads.</summary>
	private string Shown()
	{
		List<string> lines = IsOver ? OverLines() : RunningLines();

		return $"{_alignLeft}{_brand}{string.Join(_lineBreak, lines)}{_alignEnd}";
	}

	/// <summary>The hunt as plain text for a client's mod: target, team, clock and the countdown - or the result.</summary>
	private string[] DataParts()
	{
		string team = $"{TeamScore} {Plural(Goal)}{_collectedSuffix}";

		if (IsOver)
		{
			return [_overPrefix + Result, team];
		}

		string target = $"{RunSettings.LabelOf(Goal)} {TimeFormatter.FormatTime(TargetTime)}";
		string countdown = CountdownData();

		return countdown == null ? [target, team, ClockData()] : [target, team, ClockData(), countdown];
	}

	/// <summary>Paused, the snipe window, or the time to the next level; null when there is none.</summary>
	private string CountdownData()
	{
		if (Paused)
		{
			return _paused;
		}

		if (Snipe != null)
		{
			return _snipePrefix + Short(Snipe.Value);
		}

		return NextLevel == null ? null : _nextPrefix + Short(NextLevel.Value);
	}

	private string ClockData()
	{
		if (Overtime)
		{
			return _overtime;
		}

		return CountsUp ? Short(Clock) + _playedSuffix : Short(Clock) + _leftSuffix;
	}

	/// <summary>
	///     The running hunt for everyone, in as few lines as the small message box allows: the medal, the clock and
	///     the countdown big, then what the team has and what a skip costs, then who took the level.
	/// </summary>
	private List<string> RunningLines()
	{
		string target = $"{MedalSprite(Goal)} <b>{RunSettings.LabelOf(Goal)} {TimeFormatter.FormatTime(TargetTime)}</b>";
		List<string> clock = [ClockShown()];
		string countdown = CountdownShown();

		if (countdown != null)
		{
			clock.Add(countdown);
		}

		if (QuotaNeed > 0)
		{
			clock.Add($"{Strong(LevelMedalists.Count)}{Tinted(_dim, $"/{QuotaNeed} have it")}");
		}

		List<string> lines =
		[
			$"{_bigSize}{Tinted(_text, target)}{_clockColumn}{string.Join(_dot, clock)}{_sizeEnd}", TeamLine()
		];

		lines.AddRange(Leaders.Select(leader => $"{_smallSize}{leader}{_sizeEnd}"));

		return lines;
	}

	/// <summary>The end for everyone: the result big, what the team collected, then the titles.</summary>
	private List<string> OverLines()
	{
		List<string> lines =
		[
			$"{_bigSize}{Tinted(_text, $"<b>{_over}</b>")}{_sizeEnd}",
			$"{Tinted(_text, $"<b>{TeamScore}</b>")} {Tinted(_dim, Plural(Goal) + _collectedSuffix)}{_dot}"
			+ Tinted(_text, Result)
		];

		lines.AddRange(Leaders);

		return lines;
	}

	/// <summary>
	///     "Team 8 ATs · Level 16 · Gold 2 · Penalties 1 · Skip -5:00": what the team has, the free skip medal's and the
	///     penalties' counts where the rules have them, and what leaving the level would cost. The line is dim as a
	///     whole and only its values have a color, which keeps the message short.
	/// </summary>
	private string TeamLine()
	{
		List<string> parts =
		[
			$"{(ScoresPoints ? "Lobby" : "Team")} {Strong(TeamScore)} {Plural(Goal)}",
			$"Level {Strong(LevelNumber)}"
		];

		if (HasSkipMedal)
		{
			parts.Add($"{MedalSprite(SkipMedal)} {Strong(Golds)}");
		}

		if (HasFreeSkips)
		{
			parts.Add($"Free skips {Strong(FreeSkips)}");
		}

		if (!CountsUp && PenaltyMs > 0)
		{
			parts.Add($"Penalties {Strong(Penalties)}");
		}

		string skip = SkipShown();

		if (skip != null)
		{
			parts.Add(skip);
		}

		return Tinted(_dim, string.Join(" · ", parts));
	}

	private static string Strong(int count)
	{
		return Tinted(_text, $"<b>{count.ToString(CultureInfo.InvariantCulture)}</b>");
	}

	/// <summary>What leaving the level would cost the team right now; null once the team has it.</summary>
	private string SkipShown()
	{
		string price = NextSkip switch
		{
			SkipKind.Gold => Tinted(_calm, $"<b>free</b> ({RunSettings.LabelOf(SkipMedal)})"),
			SkipKind.FreeSkip => Tinted(_calm, $"<b>free</b> ({FreeSkips} left)"),
			SkipKind.Penalty => Tinted(_alert, $"<b>-{Short(TimeSpan.FromMilliseconds(PenaltyMs))}</b>"),
			SkipKind.None => Tinted(_calm, "<b>free</b>"),
			_ => null
		};

		return price == null ? null : $"Skip {price}";
	}

	/// <summary>Paused, the snipe window in red, or the time to the next level; null when there is none.</summary>
	private string CountdownShown()
	{
		if (Paused)
		{
			return Tinted(_calm, $"<b>{_paused}</b>");
		}

		if (Snipe != null)
		{
			return Tinted(_alert, $"{_snipePrefix}<b>{Short(Snipe.Value)}</b>");
		}

		if (NextLevel == null)
		{
			return null;
		}

		return $"{Tinted(_dim, _nextPrefix.Trim())} {Tinted(_text, $"<b>{Short(NextLevel.Value)}</b>")}";
	}

	/// <summary>The clock, red in its last minute and in overtime: time left or time played.</summary>
	private string ClockShown()
	{
		if (Overtime)
		{
			return $"{Tinted(_alert, $"<b>{Short(Clock)}</b>")} {Tinted(_alert, _overtime)}";
		}

		if (CountsUp)
		{
			return $"{Tinted(_text, $"<b>{Short(Clock)}</b>")} {Tinted(_dim, _playedSuffix.Trim())}";
		}

		string time = Tinted(Clock.TotalSeconds < 60 ? _alert : _text, $"<b>{Short(Clock)}</b>");

		return $"{time} {Tinted(_dim, _leftSuffix.Trim())}";
	}

	/// <summary>"G 00:40.123", or nothing when the hunt has no free skip medal.</summary>
	private string SkipPart()
	{
		return SkipTime > 0d ? $"{RunSettings.LabelOf(SkipMedal)} {TimeFormatter.FormatTime(SkipTime)}" : "";
	}

	/// <summary>What stands behind the points, each with its mark.</summary>
	private string ExtrasPart()
	{
		return $"{TeamsPart()}{PlaylistPart()}{InvalidPart()}{VotesPart()}{CodePart()}{ProgressPart()}{TimesPart()}"
		       + $"{LostPart()}{TimeoutPart()}{NextPart()}";
	}

	/// <summary>"7656119...:3:1": each player's Steam id, medals and firsts.</summary>
	private string MedalsPart()
	{
		return string.Join(" ", Medals.Select(pair => $"{pair.Key.ToString(CultureInfo.InvariantCulture)}:"
		                                              + $"{pair.Value.ToString(CultureInfo.InvariantCulture)}:"
		                                              + FirstsOf(pair.Key).ToString(CultureInfo.InvariantCulture)));
	}

	private int FirstsOf(ulong steamId)
	{
		return Firsts.TryGetValue(steamId, out int firsts) ? firsts : 0;
	}

	/// <summary>"7656119...:3 7656119...:1": each player's Steam id and medals or points.</summary>
	private static string CountsPart(Dictionary<ulong, int> counts)
	{
		return string.Join(" ", counts.Select(pair => $"{pair.Key.ToString(CultureInfo.InvariantCulture)}:"
		                                              + pair.Value.ToString(CultureInfo.InvariantCulture)));
	}

	/// <summary>" | Free4All 7656119...:18", or nothing for one team.</summary>
	private string PointsPart()
	{
		if (!ScoresPoints)
		{
			return "";
		}

		return _separator + _pointsMark + " " + CountsPart(Points);
	}

	/// <summary>" | Teams 7656119...:1", or nothing without teams.</summary>
	private string TeamsPart()
	{
		return HasTeams ? _separator + _teamsMark + CountsPart(Teams) : "";
	}

	private string PlaylistPart()
	{
		return FixedPlaylist ? _separator + _playlistMark : "";
	}

	private string InvalidPart()
	{
		return Invalid ? _separator + _invalidMark : "";
	}

	private string VotesPart()
	{
		return VotesClosed ? _separator + _votesClosedMark : "";
	}

	private string CodePart()
	{
		return RuleCode == null ? "" : _separator + _codeMark + RuleCode;
	}

	private string ProgressPart()
	{
		return Progress == null ? "" : _separator + _progressMark + Progress.Write();
	}

	/// <summary>" | Times 1385123 18000 -1": the clock, the snipe window and the next level, or nothing once the hunt is over.</summary>
	private string TimesPart()
	{
		return IsOver ? "" : $"{_separator}{_timesMark}{Milliseconds(Clock)} {Milliseconds(Snipe)} {Milliseconds(NextLevel)}";
	}

	private string LostPart()
	{
		return LostMs == null ? "" : _separator + _lostMark + LostMs.Value.ToString(CultureInfo.InvariantCulture);
	}

	private string TimeoutPart()
	{
		return RanOutOfTime ? _separator + _timeoutMark : "";
	}

	private static string Milliseconds(TimeSpan? time)
	{
		int milliseconds = time == null ? _noTime : Math.Max(0, (int)time.Value.TotalMilliseconds);

		return milliseconds.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>" | Next uid | name | author | 00:42.310 | 00:45.000 | 2808079413", or nothing while no level is known.</summary>
	private string NextPart()
	{
		return Next == null ? "" : _separator + NextData(Next);
	}

	private static string NextData(NextLevelView next)
	{
		string[] parts =
		[
			_nextMark + Safe(next.LevelUid), Name(next.Name), Name(next.Author), next.TargetTime, next.SkipTime,
			next.WorkshopId.ToString(CultureInfo.InvariantCulture)
		];

		return string.Join(_separator, parts);
	}

	private static string Name(string name)
	{
		string safe = Safe(name);

		return safe.Length > _longestName ? safe.Substring(0, _longestName).Trim() : safe;
	}

	/// <summary><paramref name="text" /> without what the hidden block is built from.</summary>
	private static string Safe(string text)
	{
		return (text ?? "").Replace('|', ' ').Replace('<', ' ').Replace('>', ' ').Trim();
	}

	/// <summary>"Penalty 300000 2 1 0 7": the next skip, the penalty, the golds, penalties and free skips, and the level's number.</summary>
	private string CostPart()
	{
		return $"{NextSkip} {PenaltyMs.ToString(CultureInfo.InvariantCulture)} "
		       + $"{Golds.ToString(CultureInfo.InvariantCulture)} {Penalties.ToString(CultureInfo.InvariantCulture)} "
		       + $"{FreeSkips.ToString(CultureInfo.InvariantCulture)} {LevelNumber.ToString(CultureInfo.InvariantCulture)}";
	}

	private static string[] Split(string part)
	{
		return part.Split([_separator], StringSplitOptions.None).Select(piece => piece.Trim()).ToArray();
	}

	/// <summary>The number at <paramref name="field" /> behind each Steam id. Players without that field are left out.</summary>
	private static Dictionary<ulong, int> ReadCounts(string part, int field)
	{
		return part.Split([' '], StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split(':'))
			.Where(pair => pair.Length > field).ToDictionary(pair => ulong.Parse(pair[0], CultureInfo.InvariantCulture),
				pair => int.Parse(pair[field], CultureInfo.InvariantCulture));
	}

	/// <summary>The hidden parts after the free skip medal: the medals, the skip's cost, who took the level and the extras.</summary>
	private static CommunityMessage WithHidden(CommunityMessage message, string[] hiddenParts)
	{
		if (hiddenParts.Length < _fixedParts)
		{
			return message;
		}

		message.Medals = ReadCounts(hiddenParts[1], 1);
		message.Firsts = ReadCounts(hiddenParts[1], 2);

		string[] cost = hiddenParts[2].Split(' ');

		if (cost.Length < _costFields || !Enum.IsDefined(typeof(SkipKind), cost[0]))
		{
			throw new FormatException($"'{hiddenParts[2]}' is no skip cost.");
		}

		message.NextSkip = (SkipKind)Enum.Parse(typeof(SkipKind), cost[0]);
		message.PenaltyMs = int.Parse(cost[1], CultureInfo.InvariantCulture);
		message.Golds = int.Parse(cost[2], CultureInfo.InvariantCulture);
		message.Penalties = int.Parse(cost[3], CultureInfo.InvariantCulture);
		message.FreeSkips = int.Parse(cost[4], CultureInfo.InvariantCulture);
		message.LevelNumber = int.Parse(cost[5], CultureInfo.InvariantCulture);
		message.LevelMedalists = hiddenParts[3].Split([' '], StringSplitOptions.RemoveEmptyEntries)
			.Select(id => ulong.Parse(id, CultureInfo.InvariantCulture)).ToList();

		ReadExtras(message, hiddenParts.Skip(_fixedParts).ToList());

		return message;
	}

	/// <summary>What only some messages carry: the points, the teams, the playlist's mark, the rule code and the level up next.</summary>
	private static void ReadExtras(CommunityMessage message, List<string> extras)
	{
		List<string> marks = extras.TakeWhile(part => !part.StartsWith(_nextMark)).ToList();
		string points = marks.FirstOrDefault(part => part.StartsWith(_pointsMark));
		string teams = marks.FirstOrDefault(part => part.StartsWith(_teamsMark));
		string lost = marks.FirstOrDefault(part => part.StartsWith(_lostMark));
		string progress = marks.FirstOrDefault(part => part.StartsWith(_progressMark));

		message.FixedPlaylist = marks.Contains(_playlistMark);
		message.Invalid = marks.Contains(_invalidMark);
		message.RanOutOfTime = marks.Contains(_timeoutMark);
		message.VotesClosed = marks.Contains(_votesClosedMark);
		message.RuleCode = marks.FirstOrDefault(part => part.StartsWith(_codeMark))?.Substring(_codeMark.Length);
		message.Progress = progress == null ? null : HuntProgress.Read(progress.Substring(_progressMark.Length));
		message.LostMs = lost == null ? null : int.Parse(lost.Substring(_lostMark.Length), CultureInfo.InvariantCulture);
		message.Next = ReadNext(extras.Skip(marks.Count).ToList());
		ReadTimes(message, marks.FirstOrDefault(part => part.StartsWith(_timesMark)));
		message.Teams = teams == null ? new Dictionary<ulong, int>() : ReadCounts(teams.Substring(_teamsMark.Length), 1);

		if (points == null)
		{
			return;
		}

		message.ScoresPoints = true;
		message.Points = ReadCounts(points.Substring(_pointsMark.Length), 1);
	}

	/// <summary>The exact times in place of the whole seconds. A hunt that is over has none.</summary>
	private static void ReadTimes(CommunityMessage message, string times)
	{
		if (times == null)
		{
			return;
		}

		TimeSpan?[] read = times.Substring(_timesMark.Length).Split(' ').Select(ReadMilliseconds).ToArray();

		if (read.Length < 3 || read[0] == null)
		{
			throw new FormatException($"'{times}' is missing a time.");
		}

		message.Clock = read[0].Value;
		message.Snipe = read[1];
		message.NextLevel = read[2];
	}

	private static TimeSpan? ReadMilliseconds(string text)
	{
		int milliseconds = int.Parse(text, CultureInfo.InvariantCulture);

		return milliseconds == _noTime ? null : TimeSpan.FromMilliseconds(milliseconds);
	}

	private static NextLevelView ReadNext(List<string> parts)
	{
		if (parts.Count < _nextParts)
		{
			return null;
		}

		return NextLevelView.FromMessage(parts[0].Substring(_nextMark.Length), parts[1], parts[2], parts[3], parts[4],
			WorkshopId(parts));
	}

	/// <summary>The last part of the level up next, which the first beta of 3.1.0 did not write.</summary>
	private static ulong WorkshopId(List<string> parts)
	{
		return parts.Count > _nextParts ? ulong.Parse(parts[_nextParts], CultureInfo.InvariantCulture) : 0UL;
	}

	private static CommunityMessage WithSkip(CommunityMessage message, string hidden)
	{
		if (hidden == "")
		{
			return message;
		}

		CommunityMessage skip = Target(hidden);
		message.SkipMedal = skip.Goal;
		message.SkipTime = skip.TargetTime;

		return message;
	}

	private static CommunityMessage Parse(string[] parts)
	{
		if (parts[0].StartsWith(_overPrefix))
		{
			return new CommunityMessage { Result = parts[0].Substring(_overPrefix.Length), TeamScore = Team(parts.Last()) };
		}

		if (parts.Length < 3)
		{
			throw new FormatException("A running hunt's message has at least three parts.");
		}

		CommunityMessage message = Target(parts[0]);
		message.TeamScore = Team(parts[1]);
		ReadClock(message, parts[2]);

		if (parts.Length < 4)
		{
			return message;
		}

		if (parts[3] == _paused)
		{
			message.Paused = true;
			return message;
		}

		if (parts[3].StartsWith(_snipePrefix))
		{
			message.Snipe = Time(Without(parts[3], _snipePrefix, ""));
			return message;
		}

		message.NextLevel = Time(Without(parts[3], _nextPrefix, ""));

		return message;
	}

	/// <summary>"AT 00:42.310": the goal's label and its time, or "WR any" where any finish takes the level.</summary>
	private static CommunityMessage Target(string part)
	{
		int space = part.IndexOf(' ');

		if (space < 0)
		{
			throw new FormatException($"'{part}' is no medal and time.");
		}

		string label = part.Substring(0, space);
		HuntMedal goal = Enum.GetValues(typeof(HuntMedal)).Cast<HuntMedal>()
			.FirstOrDefault(medal => RunSettings.LabelOf(medal) == label);

		string time = part.Substring(space + 1);

		if (time == TimeFormatter.FormatTime(TimeFormatter.NoLimit))
		{
			return new CommunityMessage { Goal = goal, TargetTime = TimeFormatter.NoLimit };
		}

		if (!TimeSpan.TryParseExact(time, _timeFormats, CultureInfo.InvariantCulture,
			    out TimeSpan target))
		{
			throw new FormatException($"'{part}' has no time.");
		}

		return new CommunityMessage { Goal = goal, TargetTime = target.TotalSeconds };
	}

	/// <summary>"7 ATs collected": the count in front.</summary>
	private static int Team(string part)
	{
		return int.Parse(part.Split(' ')[0], CultureInfo.InvariantCulture);
	}

	/// <summary>"23:05" or "1:02:00".</summary>
	private static TimeSpan Time(string part)
	{
		int[] fields = part.Split(':').Select(field => int.Parse(field, CultureInfo.InvariantCulture)).ToArray();

		if (fields.Length < 2 || fields.Length > 3)
		{
			throw new FormatException($"'{part}' is no time.");
		}

		int hours = fields.Length == 3 ? fields[0] : 0;

		return new TimeSpan(hours, fields[fields.Length - 2], fields[fields.Length - 1]);
	}

	/// <summary>"23:05 left", "12:40 played" or "Overtime".</summary>
	private static void ReadClock(CommunityMessage message, string part)
	{
		if (part == _overtime)
		{
			message.Overtime = true;
			return;
		}

		if (part.EndsWith(_playedSuffix))
		{
			message.CountsUp = true;
			message.Clock = Time(Without(part, "", _playedSuffix));
			return;
		}

		message.Clock = Time(Without(part, "", _leftSuffix));
	}

	private static string Without(string part, string prefix, string suffix)
	{
		if (!part.StartsWith(prefix) || !part.EndsWith(suffix))
		{
			throw new FormatException($"'{part}' does not read '{prefix}...{suffix}'.");
		}

		return part.Substring(prefix.Length, part.Length - prefix.Length - suffix.Length);
	}
}
