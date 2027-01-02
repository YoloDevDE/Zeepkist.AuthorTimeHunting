using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Hud;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using UnityEngine;

namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     The Medals card's rows: the medals the settings pick, fastest first, with your best run among them where it
///     stands. Each row is the medal's label, its time, a check once beaten and how far your best run is from it, as
///     the Labels, Times and Colors settings say; mirrored, the row reads from the right.
/// </summary>
public class MedalsCard : HudBlock
{
	private const string _heading = "Medals";

	/// <summary>The widest difference a medal shows, which Compact leaves out.</summary>
	private const string _widestDiff = "+00:00.000";

	/// <summary>The widest time a medal shows.</summary>
	private const string _widestTime = "00:00.000";

	/// <summary>Your time before you have one, as many characters as <see cref="_widestTime" />.</summary>
	private const string _noTime = "--:--.---";

	/// <summary>What your row says when your name does not fit where the medals' labels go.</summary>
	private const string _personalBest = "PB";

	/// <summary>How big the check is, against its row.</summary>
	private const float _checkShare = 0.7f;

	/// <summary>How much of a medal the hunt does not need is left to see.</summary>
	private const float _unneededAlpha = 0.4f;

	/// <summary>Every medal a level can have a time for; the labels' column is as wide as the widest of their words.</summary>
	private static readonly HuntMedal[] _labeled =
	[
		HuntMedal.WorldRecord, HuntMedal.Apex, HuntMedal.Expert, HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver,
		HuntMedal.Bronze,
	];

	private readonly MedalArt _medals;

	public MedalsCard(MedalArt medals)
		: base("ATH Medals", HudTarget.Medals)
	{
		_medals = medals;
	}

	public override HudWindow Window => Plugin.Instance.MyConfig.MedalsWindow;

	protected override LevelCardLayout Layout => Plugin.Instance.MyConfig.MedalsLayout.Value;

	public override bool Shows(RunHudView view)
	{
		return view != null && Plugin.Instance.MyConfig.ShowLevelCardMedals.Value;
	}

	/// <summary>
	///     The medals the settings pick, by time, fastest first, then your best run: as long as it beats none of them,
	///     at the bottom; once it does, right above the fastest one it beats, which shows its check.
	/// </summary>
	protected override void DrawRows(ImGui gui, RunHudView view, AthCtx ctx)
	{
		Level level = ctx.CurrentLevel;
		List<(HuntMedal Medal, double Time)> medals = MedalLadder.Listed(
			level,
			view,
			Plugin.Instance.MyConfig.LevelCardMedals.Value
		);
		int you = medals.FindIndex(medal => MedalLadder.Beaten(level, medal.Time));
		List<Action> rows = medals.Select(medal => (Action)(() => DrawMedal(gui, view, level, medal.Medal, medal.Time, Compact)))
			.ToList();

		rows.Insert(you < 0 ? medals.Count : you, () => DrawYou(gui, level));

		if (Flipped())
		{
			rows.Reverse();
		}

		DrawHeading(gui, _heading);
		rows.ForEach(row => row());
		gui.AddSpacing();
	}

	/// <summary>
	///     How wide the rows are: the label, the time, the check and the difference, as far as they show. Compact
	///     leaves the difference out while the time shows.
	/// </summary>
	protected override float RowsWidth(ImGui gui)
	{
		float gap = Gap(gui);
		float time = ShowsTime() ? TimeWidth(gui) + gap : 0f;

		float rows = LabelWidth(gui) + gap + time + CheckWidth(gui) + (gap + DeltaWidth(gui)) * DeltaShare(Compact);

		return Mathf.Max(rows, HeadingWidth(gui, _heading));
	}

	private static float CheckWidth(ImGui gui)
	{
		return Square(gui) * _checkShare;
	}

	/// <summary>
	///     How far the difference is out: not at all while the Times setting leaves it out, and only Compact's share
	///     of it while the time shows beside it.
	/// </summary>
	private static float DeltaShare(float compact)
	{
		return Plugin.Instance.MyConfig.MedalTimes.Value switch
		{
			MedalTimeMode.TimeAndDelta => 1f - compact,
			MedalTimeMode.Delta => 1f,
			_ => 0f,
		};
	}

	private static float DeltaWidth(ImGui gui)
	{
		return UiText.Width(gui, _widestDiff, gui.Style.Layout.TextSize) * Stretch();
	}

	private static Color32 DiffColour(bool ahead, bool needed)
	{
		if (!needed)
		{
			return Color.Style.Text.Muted;
		}

		return ahead ? Color.Style.Split.Good : Color.Style.Split.Bad;
	}

	private static void DrawCheck(ImGui gui, ImRect rect, bool beaten)
	{
		if (!beaten)
		{
			return;
		}

		UiIcons.Draw(gui, rect, UiIcon.Check, Color.Style.Status.Positive);
	}

	/// <summary>
	///     Your best run against the medal's time: "-1.234" in green, "+0.567" in orange, gray for a medal the hunt
	///     does not need. Nothing without a time, while the Times setting leaves it out, or while Compact hides it.
	/// </summary>
	private static void DrawDiff(
		ImGui gui,
		Level level,
		double time,
		bool ahead,
		bool needed,
		ImRect rect,
		float size,
		float shown
	)
	{
		if (level == null || level.PersonalBestTime < 0 || shown <= 0f)
		{
			return;
		}

		Line(gui, TimeFormatter.FormatDelta(level.PersonalBestTime - time), DiffColour(ahead, needed), rect, size);
	}

	/// <summary>A dash under every digit of the medals' times. A dash is narrower, so each is centered in a digit's room.</summary>
	private static void DrawNoTime(ImGui gui, ImRect rect, float size)
	{
		float fitted = UiText.Fit(gui, _widestTime, size, rect.W);
		float x = Mirrored() ? rect.Right - UiText.Width(gui, _widestTime, fitted) : rect.X;

		for (int i = 0; i < _noTime.Length; i++)
		{
			float width = UiText.Width(gui, _widestTime[i].ToString(), fitted);

			UiText.Draw(
				gui,
				_noTime[i].ToString(),
				Color.Style.Text.Yours,
				new ImRect(x - width, rect.Y, width * 3f, rect.H),
				fitted,
				0.5f
			);
			x += width;
		}
	}

	/// <summary>
	///     Your name where the medals' labels go, or "PB" when it does not fit there, and your best run after it while
	///     the Times setting shows any numbers.
	/// </summary>
	private static void DrawYou(ImGui gui, Level level)
	{
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.GetRowHeight());
		float size = gui.Style.Layout.TextSize;
		float label = LabelWidth(gui);
		float timeLeft = row.X + label + Gap(gui);

		Line(gui, YouLabel(gui, label), Color.Style.Text.Yours, Placed(row, row.X, label), size);

		if (Plugin.Instance.MyConfig.MedalTimes.Value == MedalTimeMode.None)
		{
			return;
		}

		ImRect time = Placed(row, timeLeft, row.Right - timeLeft);

		if (level == null || level.PersonalBestTime < 0)
		{
			DrawNoTime(gui, time, size);
			return;
		}

		Line(gui, TimeFormatter.FormatTime(level.PersonalBestTime), Color.Style.Text.Yours, time, size);
	}

	/// <summary>Whether the rows go slowest first, from the bottom up.</summary>
	private static bool Flipped()
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return config.MedalsWindow.Flipped(config.MedalsMirrorVertical);
	}

	private static float Gap(ImGui gui)
	{
		return gui.Style.Layout.InnerSpacing * 2f * Stretch();
	}

	private static string LabelText(MedalLabelMode mode, HuntMedal medal)
	{
		return mode switch
		{
			MedalLabelMode.IconAndName or MedalLabelMode.Name => RunSettings.NameOf(medal),
			MedalLabelMode.IconAndAbbreviation or MedalLabelMode.Abbreviation => RunSettings.LabelOf(medal),
			_ => "",
		};
	}

	/// <summary>
	///     How wide the labels' column is: the picture, the widest medal word, or both, and never too narrow for
	///     "PB".
	/// </summary>
	private static float LabelWidth(ImGui gui)
	{
		MedalLabelMode mode = Plugin.Instance.MyConfig.MedalLabels.Value;
		float size = gui.Style.Layout.TextSize;
		float icon = ShowsIcon(mode) ? Square(gui) : 0f;
		float words = _labeled.Max(medal => UiText.Width(gui, LabelText(mode, medal), size));
		float between = icon > 0f && words > 0f ? gui.Style.Layout.InnerSpacing : 0f;

		return Mathf.Max(icon + between + words * Stretch(), UiText.Width(gui, _personalBest, size));
	}

	/// <summary>One line of text, smaller where it would not fit; against the right edge while mirrored.</summary>
	private static void Line(ImGui gui, string text, Color32 colour, ImRect rect, float size)
	{
		float alignX = Mirrored() ? 1f : 0f;
		ImTextSettings settings = new(UiText.Fit(gui, text, size, rect.W), alignX, 0.5f, false, ImTextOverflow.Ellipsis);

		gui.Text(text.AsSpan(), in settings, colour, rect);
	}

	private static bool Mirrored()
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		return config.MedalsWindow.Mirrored(config.MedalsMirrorHorizontal);
	}

	/// <summary>A piece of the row from <paramref name="x" /> on, measured from the right edge instead while mirrored.</summary>
	private static ImRect Placed(ImRect row, float x, float width)
	{
		if (!Mirrored())
		{
			return new ImRect(x, row.Y, width, row.H);
		}

		return new ImRect(row.Right - (x - row.X) - width, row.Y, width, row.H);
	}

	private static bool ShowsIcon(MedalLabelMode mode)
	{
		return mode is MedalLabelMode.IconAndName or MedalLabelMode.IconAndAbbreviation or MedalLabelMode.Icon;
	}

	private static bool ShowsTime()
	{
		MedalTimeMode mode = Plugin.Instance.MyConfig.MedalTimes.Value;

		return mode is MedalTimeMode.TimeAndDelta or MedalTimeMode.Time;
	}

	/// <summary>How big a picture in a row is, whatever the Height setting makes of the row.</summary>
	private static float Square(ImGui gui)
	{
		return gui.GetRowHeight() / UiScale.Factor(Plugin.Instance.MyConfig.MedalsWindow.Height.Value);
	}

	/// <summary>How far the Width setting stretches the columns.</summary>
	private static float Stretch()
	{
		return UiScale.Factor(Plugin.Instance.MyConfig.MedalsWindow.Width.Value);
	}

	/// <summary>The medal's words in its own color, or as the Shades say: white while the hunt needs it, gray otherwise.</summary>
	private static Color32 TextColour(HuntMedal medal, bool needed)
	{
		if (!needed)
		{
			return Color.Style.Text.Muted;
		}

		if (Plugin.Instance.MyConfig.MedalColors.Value == MedalColorMode.Shades)
		{
			return Color.Style.Text.Strong;
		}

		return MedalColours.Of(medal);
	}

	private static float TimeWidth(ImGui gui)
	{
		return UiText.Width(gui, _widestTime, gui.Style.Layout.TextSize) * Stretch();
	}

	private static string YouLabel(ImGui gui, float width)
	{
		string name = PlayerBar.PlayerName();

		return UiText.Width(gui, name, gui.Style.Layout.TextSize) <= width ? name : _personalBest;
	}

	/// <summary>The medal's picture in its color, half see-through while the hunt does not need it, as the window behind it is too.</summary>
	private void DrawIcon(ImGui gui, ImRect rect, HuntMedal medal, bool needed)
	{
		if (rect.W <= 0f)
		{
			return;
		}

		ImMeshBuffer buffer = gui.MeshBuffer;
		int first = buffer.VerticesCount;

		UiWidgets.Medal(gui, rect, _medals.Of(medal), needed ? MedalColours.Of(medal) : Color.Style.Text.Muted);

		if (needed)
		{
			return;
		}

		for (int i = first; i < buffer.VerticesCount; i++)
		{
			buffer.Vertices[i].Color.a = (byte)(buffer.Vertices[i].Color.a * _unneededAlpha);
		}
	}

	/// <summary>The medal's picture and its words, as the Labels setting picks them.</summary>
	private void DrawLabel(ImGui gui, ImRect row, HuntMedal medal, bool needed, Color32 colour, float size)
	{
		MedalLabelMode mode = Plugin.Instance.MyConfig.MedalLabels.Value;
		float icon = ShowsIcon(mode) ? Mathf.Min(row.H, Square(gui)) : 0f;
		float textLeft = row.X + (ShowsIcon(mode) ? icon + gui.Style.Layout.InnerSpacing : 0f);
		string text = LabelText(mode, medal);

		DrawIcon(gui, RunBarBand.Centered(Placed(row, row.X, icon), icon, icon), medal, needed);

		if (text.Length == 0)
		{
			return;
		}

		Line(gui, text, colour, Placed(row, textLeft, row.X + LabelWidth(gui) - textLeft), size);
	}

	/// <summary>
	///     A medal's label, its time, a check once beaten, and once you have a time, how far your best run is from it:
	///     green where it is faster, orange where it still has to get there. A medal above the target, which the hunt
	///     does not need, is gray.
	/// </summary>
	private void DrawMedal(ImGui gui, RunHudView view, Level level, HuntMedal medal, double time, float compact)
	{
		bool needed = RunSettings.LadderIndex(medal) >= RunSettings.LadderIndex(view.Goal);
		bool beaten = MedalLadder.Beaten(level, time);
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.GetRowHeight());
		float size = gui.Style.Layout.TextSize;
		float gap = Gap(gui);
		float x = row.X + LabelWidth(gui) + gap;
		Color32 colour = TextColour(medal, needed);

		DrawLabel(gui, row, medal, needed, colour, size);

		if (ShowsTime())
		{
			Line(gui, TimeFormatter.FormatTime(time), colour, Placed(row, x, TimeWidth(gui)), size);
			x += TimeWidth(gui) + gap;
		}

		float check = Mathf.Min(row.H, Square(gui)) * _checkShare;

		ImRect checkColumn = Placed(row, x, check);

		DrawCheck(gui, new ImRect(checkColumn.X, row.Center.y - check * 0.5f, check, check), beaten);
		DrawDiff(
			gui,
			level,
			time,
			beaten && needed,
			needed,
			Placed(row, x + check + gap, DeltaWidth(gui)),
			size,
			DeltaShare(compact)
		);
	}
}
