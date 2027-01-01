using AuthorTimeHunting.UI.Toolkit;
using UnityEngine;

namespace AuthorTimeHunting.Util;

/// <summary>
///     Every color the mod draws, hung off <see cref="Color" />: <c>Color.Style.Split.Good</c>. Attempts, splits, skips and the
///     clock have groups of their own, named after what they mean. Use those before a status.
///     Nested types on purpose - the palette reads as one table. The only such exception.
/// </summary>
public static class ColorExtensions
{
	private static readonly StyleColors _darkStyle = new(false);

	private static readonly StyleColors _lightStyle = new(true);

	private static readonly ZeepkistColors _darkZeepkist = new(false);

	private static readonly ZeepkistColors _lightZeepkist = new(true);

	extension(Color)
	{
		/// <summary>The palette for ATH's own windows, dark or light with the ZeepSDK theme.</summary>
		public static StyleColors Style => UiTheme.IsLight ? _lightStyle : _darkStyle;

		public static ZeepkistColors Zeepkist => UiTheme.IsLight ? _lightZeepkist : _darkZeepkist;

		/// <summary>The palette for text drawn over the race itself, which stays dark whatever the theme.</summary>
		public static StyleColors HudStyle => _darkStyle;

		public static ZeepkistColors HudZeepkist => _darkZeepkist;

		/// <summary>
		///     Reads <c>RRGGBB</c> or <c>RRGGBBAA</c>, with or without a leading <c>#</c>.
		///     Anything unreadable becomes magenta, so a typo shows up on screen.
		/// </summary>
		public static Color FromHex(string hex)
		{
			if (string.IsNullOrWhiteSpace(hex))
			{
				return Color.magenta;
			}

			string trimmed = hex.Trim();
			string html = trimmed.StartsWith("#") ? trimmed : "#" + trimmed;

			if (!ColorUtility.TryParseHtmlString(html, out Color parsed))
			{
				return Color.magenta;
			}

			return parsed;
		}

		/// <summary>
		///     <c>#RRGGBB</c> for a TextMeshPro tag. Alpha is left off so a tag cannot hide its own text.
		/// </summary>
		public static string ToHex(Color32 color)
		{
			return $"#{color.r:X2}{color.g:X2}{color.b:X2}";
		}
	}

	/// <summary>The mod's own palette, for a dark back or a light one.</summary>
	public class StyleColors
	{
		public StyleColors(bool light)
		{
			Text = new TextColors(light);
			Status = new StatusColors(light);
			Attempt = new AttemptColors(light);
			Split = new SplitColors(light);
			Skip = new SkipColors(light);
			Clock = new ClockColors(light);
			Surface = new SurfaceColors(light);
			Tier = new TierColors(light);
			Value = new ValueColors(light);
		}

		public TextColors Text { get; }

		public StatusColors Status { get; }

		public AttemptColors Attempt { get; }

		public SplitColors Split { get; }

		public SkipColors Skip { get; }

		public ClockColors Clock { get; }

		public ActionColors Action { get; } = new();

		public SurfaceColors Surface { get; }

		public TierColors Tier { get; }

		public ValueColors Value { get; }
	}

	/// <summary>What written text is worth: body, aside, heading, and the words that carry their own color.</summary>
	public class TextColors
	{
		public TextColors(bool light)
		{
			Default = light ? new Color32(28, 30, 34, 255) : new Color32(230, 230, 230, 255);
			Strong = light ? new Color32(10, 10, 12, 255) : new Color32(255, 255, 255, 255);
			Muted = light ? new Color32(64, 64, 64, 255) : new Color32(172, 172, 172, 255);
			Section = light ? new Color32(150, 75, 10, 255) : new Color32(255, 212, 166, 255);
			Command = light ? new Color32(15, 115, 25, 255) : new Color32(122, 255, 122, 255);
			LevelName = light ? new Color32(0, 90, 150, 255) : new Color32(100, 210, 255, 255);
			AuthorName = light ? new Color32(170, 70, 0, 255) : new Color32(255, 150, 60, 255);
			Opponent = light ? new Color32(200, 95, 0, 255) : new Color32(255, 140, 20, 255);
			Yours = light ? new Color32(0, 85, 160, 255) : new Color32(120, 200, 255, 255);
			Key = light ? new Color32(170, 70, 0, 255) : new Color32(255, 140, 0, 255);
			Tag = light ? new Color32(0, 105, 120, 255) : new Color32(52, 173, 188, 255);
		}

		public Color32 Default { get; }

		/// <summary>Text that has to stand out most: white on a dark back, near black on a light one.</summary>
		public Color32 Strong { get; }

		public Color32 Muted { get; }

		public Color32 Section { get; }

		public Color32 Command { get; }

		public Color32 LevelName { get; }

		public Color32 AuthorName { get; }

		/// <summary>The player's own time, set apart from the medal times around it.</summary>
		public Color32 Yours { get; }

		/// <summary>The opponent of a duel looked back on, beside <see cref="Yours" />.</summary>
		public Color32 Opponent { get; }

		/// <summary>A key the player has bound, wherever the mod names one.</summary>
		public Color32 Key { get; }

		/// <summary>A tag such as where a trophy can be earned.</summary>
		public Color32 Tag { get; }
	}

	/// <summary>How a value or an outcome stands: fine, worth a look, or lost.</summary>
	public class StatusColors
	{
		public StatusColors(bool light)
		{
			Good = light ? new Color32(30, 120, 30, 255) : new Color32(66, 179, 54, 255);
			Warning = light ? new Color32(120, 80, 0, 255) : new Color32(179, 179, 0, 255);
			Positive = light ? new Color32(15, 120, 35, 255) : new Color32(80, 228, 81, 255);
			Negative = light ? new Color32(155, 100, 0, 255) : new Color32(237, 178, 39, 255);
			Bad = light ? new Color32(185, 30, 30, 255) : new Color32(255, 90, 90, 255);
			Alert = light ? new Color32(210, 0, 0, 255) : new Color32(255, 0, 0, 255);
			Info = light ? new Color32(0, 115, 135, 255) : new Color32(0, 255, 255, 255);
			Missed = light ? new Color32(170, 70, 0, 255) : new Color32(255, 150, 60, 255);
			Close = light ? new Color32(145, 105, 0, 255) : new Color32(255, 226, 84, 255);
		}

		public Color32 Good { get; }

		public Color32 Warning { get; }

		public Color32 Danger { get; } = new(191, 57, 57, 255);

		public Color32 Positive { get; }

		public Color32 Negative { get; }

		public Color32 Bad { get; }

		public Color32 Alert { get; }

		/// <summary>Worth a look, but neither good nor bad.</summary>
		public Color32 Info { get; }

		/// <summary>A target that was not reached.</summary>
		public Color32 Missed { get; }

		/// <summary>The medal is still in reach, but not by much.</summary>
		public Color32 Close { get; }
	}

	/// <summary>The number of an attempt and of how many there are.</summary>
	public class AttemptColors
	{
		public AttemptColors(bool light)
		{
			Number = light ? new Color32(170, 70, 0, 255) : new Color32(255, 140, 0, 255);
			Last = light ? new Color32(210, 0, 0, 255) : new Color32(255, 0, 0, 255);
		}

		public Color32 Number { get; }

		/// <summary>Both numbers on the last attempt a level gives.</summary>
		public Color32 Last { get; }
	}

	/// <summary>A time against another one, in the split colors the player has set in the game.</summary>
	public class SplitColors(bool light)
	{
		public Color32 Good => Shown(GameSplits.Good);

		public Color32 Bad => Shown(GameSplits.Bad);

		private Color32 Shown(Color32 color)
		{
			return light ? UiTheme.Readable(color) : color;
		}
	}

	/// <summary>What leaving a level costs or brought.</summary>
	public class SkipColors
	{
		public SkipColors(bool light)
		{
			Free = light ? new Color32(0, 115, 135, 255) : new Color32(0, 255, 255, 255);
			Penalty = light ? new Color32(185, 30, 30, 255) : new Color32(255, 90, 90, 255);
			EndsHunt = light ? new Color32(210, 0, 0, 255) : new Color32(255, 0, 0, 255);
			Broken = light ? new Color32(155, 100, 0, 255) : new Color32(237, 178, 39, 255);
		}

		public Color32 Free { get; }

		/// <summary>Time or a life lost, and the level lost with it.</summary>
		public Color32 Penalty { get; }

		public Color32 EndsHunt { get; }

		public Color32 Broken { get; }
	}

	/// <summary>The hunt's clock.</summary>
	public class ClockColors
	{
		public ClockColors(bool light)
		{
			Running = light ? new Color32(15, 120, 35, 255) : new Color32(80, 228, 81, 255);
			Low = light ? new Color32(120, 80, 0, 255) : new Color32(179, 179, 0, 255);
			Paused = light ? new Color32(145, 105, 0, 255) : new Color32(255, 226, 84, 255);
			Overtime = light ? new Color32(200, 95, 0, 255) : new Color32(255, 140, 20, 255);
		}

		public Color32 Running { get; }

		/// <summary>One more penalty, and the next one ends the hunt.</summary>
		public Color32 Low { get; }

		/// <summary>The next penalty ends the hunt, or the hunt is over.</summary>
		public Color32 Critical { get; } = new(191, 57, 57, 255);

		public Color32 Paused { get; }

		public Color32 Overtime { get; }
	}

	/// <summary>The accent a button carries, so the same action always looks the same.</summary>
	public class ActionColors
	{
		public Color32 Skip { get; } = new(46, 104, 168, 255);

		/// <summary>A switch that is off. One that is on has the blue of <see cref="Skip" />.</summary>
		public Color32 Off { get; } = new(110, 110, 110, 255);

		public Color32 Broken { get; } = new(168, 106, 34, 255);

		public Color32 Pause { get; } = new(140, 118, 26, 255);

		public Color32 Resume { get; } = new(46, 132, 60, 255);

		public Color32 Restart { get; } = new(78, 78, 122, 255);

		public Color32 Stop { get; } = new(150, 46, 46, 255);

		public Color32 Back { get; } = new(196, 98, 28, 255);
	}

	/// <summary>What is drawn behind the text: panel backgrounds, bar tracks, unlit things, plain white.</summary>
	public class SurfaceColors
	{
		public SurfaceColors(bool light)
		{
			Panel = light ? new Color32(244, 245, 248, 230) : new Color32(12, 14, 18, 214);
			Track = light ? new Color32(0, 0, 0, 44) : new Color32(255, 255, 255, 38);
			Segment = light ? new Color32(0, 0, 0, 12) : new Color32(255, 255, 255, 12);
			Backdrop = light ? new Color32(236, 238, 242, 242) : new Color32(8, 9, 12, 242);
			Veil = light ? new Color32(236, 238, 242, 176) : new Color32(8, 9, 12, 176);
			Shade = light ? new Color32(236, 238, 242, 208) : new Color32(8, 9, 12, 208);
			Dim = light ? new Color32(236, 238, 242, 130) : new Color32(8, 9, 12, 130);
			Pattern = light ? new Color32(0, 0, 0, 18) : new Color32(255, 255, 255, 14);
			Tile = light ? new Color32(0, 0, 0, 30) : new Color32(255, 255, 255, 20);
			TileHovered = light ? new Color32(0, 0, 0, 56) : new Color32(255, 255, 255, 48);
			Button = light ? new Color32(226, 229, 235, 255) : new Color32(30, 33, 40, 255);
			ButtonHovered = light ? new Color32(210, 214, 222, 255) : new Color32(46, 50, 60, 255);
			ButtonPressed = light ? new Color32(192, 197, 206, 255) : new Color32(20, 22, 27, 255);
			Outline = light ? new Color32(0, 0, 0, 84) : new Color32(255, 255, 255, 40);
			Unlit = light ? new Color32(190, 190, 190, 255) : new Color32(64, 64, 64, 255);
		}

		public Color32 Panel { get; }

		public Color32 Track { get; }

		/// <summary>An unlit segment of a digital clock: barely there, so a small clock's digits stay readable.</summary>
		public Color32 Segment { get; }

		public Color32 White { get; } = new(255, 255, 255, 255);

		/// <summary>What a screen that takes the whole game over puts over the game.</summary>
		public Color32 Backdrop { get; }

		/// <summary>
		///     The backdrop thinned until a picture behind it is still a picture.
		/// </summary>
		public Color32 Veil { get; }

		/// <summary>
		///     The backdrop for a screen the player still has to see past, like the podium's "press Y".
		/// </summary>
		public Color32 Shade { get; }

		/// <summary>Laid over the veil, the menu's backdrop: about 85 % dark, the picture still faintly behind it.</summary>
		public Color32 Dim { get; }

		/// <summary>The tint of the hex grid over the menu's backdrop: a line you notice only when you look for it.</summary>
		public Color32 Pattern { get; }

		/// <summary>A tile lifted off that backdrop, and the same tile under the pointer.</summary>
		public Color32 Tile { get; }

		public Color32 TileHovered { get; }

		/// <summary>
		///     An opaque button, so the art behind the menu does not show through it.
		/// </summary>
		public Color32 Button { get; }

		public Color32 ButtonHovered { get; }

		public Color32 ButtonPressed { get; }

		/// <summary>The hairline that keeps a button off a backdrop of its own shade.</summary>
		public Color32 Outline { get; }

		/// <summary>A lamp that is not lit yet: visible enough to be counted, faint enough to be off.</summary>
		public Color32 Unlit { get; }
	}

	/// <summary>How rare a trophy is, gray to red, the way loot games color it.</summary>
	public class TierColors
	{
		public TierColors(bool light)
		{
			Common = light ? new Color32(95, 95, 95, 255) : new Color32(190, 190, 190, 255);
			Uncommon = light ? new Color32(25, 130, 40, 255) : new Color32(90, 210, 90, 255);
			Rare = light ? new Color32(20, 85, 190, 255) : new Color32(80, 150, 255, 255);
			Epic = light ? new Color32(120, 40, 170, 255) : new Color32(190, 100, 255, 255);
			Legendary = light ? new Color32(180, 95, 0, 255) : new Color32(255, 165, 30, 255);
			Mythic = light ? new Color32(190, 20, 70, 255) : new Color32(255, 70, 120, 255);
			Stats = light ? new Color32(60, 95, 120, 255) : new Color32(130, 180, 210, 255);
		}

		public Color32 Common { get; }
		public Color32 Uncommon { get; }
		public Color32 Rare { get; }
		public Color32 Epic { get; }
		public Color32 Legendary { get; }
		public Color32 Mythic { get; }

		/// <summary>A stat of the run: a calm steel blue, apart from every tier.</summary>
		public Color32 Stats { get; }
	}

	/// <summary>The kinds of values in a description, each in the same color everywhere.</summary>
	public class ValueColors
	{
		public ValueColors(bool light)
		{
			Time = light ? new Color32(0, 85, 160, 255) : new Color32(120, 200, 255, 255);
			Speed = light ? new Color32(25, 120, 40, 255) : new Color32(140, 230, 120, 255);
		}

		public Color32 Time { get; }

		public Color32 Speed { get; }
	}

	/// <summary>Everything the game itself gives a color to.</summary>
	public class ZeepkistColors
	{
		public ZeepkistColors(bool light)
		{
			Medal = new MedalColors(light);
		}

		public MedalColors Medal { get; }
	}

	/// <summary>The colors the game gives its medals.</summary>
	public class MedalColors
	{
		public MedalColors(bool light)
		{
			AuthorText = light ? new Color32(105, 35, 125, 255) : new Color32(214, 150, 236, 255);
			Gold = light ? new Color32(140, 100, 0, 255) : new Color32(255, 214, 0, 255);
			WorldRecord = light ? new Color32(170, 60, 20, 255) : new Color32(255, 135, 85, 255);
			Apex = light ? new Color32(80, 50, 170, 255) : new Color32(170, 145, 255, 255);
			Expert = light ? new Color32(0, 110, 110, 255) : new Color32(95, 215, 205, 255);
			Silver = light ? new Color32(95, 105, 120, 255) : new Color32(205, 213, 226, 255);
			Bronze = light ? new Color32(130, 75, 35, 255) : new Color32(218, 152, 102, 255);
		}

		public Color32 Author { get; } = new(134, 56, 147, 255);

		/// <summary>The author purple, lifted on a dark back and deepened on a light one, so it reads as text.</summary>
		public Color32 AuthorText { get; }

		public Color32 Gold { get; }

		/// <summary>The other medals' colors as text, taken from their sprites.</summary>
		public Color32 WorldRecord { get; }

		public Color32 Apex { get; }

		public Color32 Expert { get; }

		public Color32 Silver { get; }

		public Color32 Bronze { get; }
	}
}
