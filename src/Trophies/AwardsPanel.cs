using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     The trophies of the run as <see cref="TrophyCard" />s in a grid, turned over one after another the way a party
///     game hands out its prizes: each one fades in and rises into its place a moment after the one before. Every
///     card can be pressed; one earned on levels shows their pictures, up to four, and opens them.
/// </summary>
public static class AwardsPanel
{
	/// <summary>How long a mythic takes to turn over, in seconds.</summary>
	private const float _turnSeconds = 0.3f;

	/// <summary>How much of a row's heading its name takes, beside Reveal Mythics.</summary>
	private const float _headingShare = 0.7f;

	/// <summary>The time between two cards starting to appear.</summary>
	private const float _stepSeconds = 0.45f;

	/// <summary>How long one card takes to fade in and settle.</summary>
	private const float _appearSeconds = 0.35f;

	/// <summary>The most pictures a card shows; past that the last place says how many more there are.</summary>
	private const int _maxPictures = 4;

	/// <summary>
	///     The card A opened big with the controller, null for none. The pointer zooms a card by resting on it, but
	///     the focus passing over cards would keep covering their neighbors.
	/// </summary>
	private static RunAward _zoomed;

	/// <summary>The hidden mythic a press turned over, null for none, and when. It turns back as soon as it is left.</summary>
	private static RunAward _turned;

	private static float _turnedAt;

	/// <summary>
	///     Draws every card that has started to appear <paramref name="since" /> seconds after the recap opened, and
	///     says how many that is, so the caller can sound each one as it comes. A pressed card earned on levels goes
	///     to <paramref name="open" />; the card of <paramref name="refocus" />, the trophy just come back from, takes
	///     the focus.
	/// </summary>
	public static int Draw(ImGui gui, IReadOnlyList<RunAward> awards, float since, RunAward refocus,
		Action<RunAward> open)
	{
		float width = gui.GetLayoutWidth();
		float gap = gui.Style.Layout.Spacing * 3f;
		float cardWidth = TrophyCard.Width(gui);
		float cardHeight = TrophyCard.Height(gui);
		int columns = Columns(width, gap, cardWidth, awards.Count);
		int rows = (awards.Count + columns - 1) / columns;
		ImRect area = gui.AddLayoutRectWithSpacing(width, rows * cardHeight + (rows - 1) * gap);
		int shown = 0;
		RunAward pointed = null;
		ImRect pointedRect = default;

		for (int i = 0; i < awards.Count; i++)
		{
			float appear = Mathf.Clamp01((since - i * _stepSeconds) / _appearSeconds);

			if (appear <= 0f)
			{
				continue;
			}

			shown++;

			float x = area.X + i % columns * (cardWidth + gap);
			float top = area.Top - i / columns * (cardHeight + gap);
			ImRect rect = new(x, top - cardHeight, cardWidth, cardHeight);
			CardState state = TrophyCard.DrawAward(gui, rect, awards[i], UiMotion.Ease(appear));

			Refocus(awards[i], refocus);
			pointed = state == CardState.Idle ? pointed : awards[i];
			pointedRect = state == CardState.Idle ? pointedRect : rect;

			if (state != CardState.Pressed || Turns(awards[i]) || !LeadsOn(awards[i]) || awards[i].LevelUids.Count == 0)
			{
				continue;
			}

			open(awards[i]);
		}

		DrawInfo(gui, gui.AddLayoutRectWithSpacing(width, InfoHeight(gui)), pointed);
		Zoom(gui, pointedRect, pointed, awards);

		return shown;
	}

	/// <summary>The heading over a row of trophies or stats, with Reveal Mythics at its right while a mythic is among them.</summary>
	public static void DrawHeading(ImGui gui, string heading, IReadOnlyList<RunAward> awards)
	{
		ImRect row = UiMetrics.Row(gui, 1.1f);
		ImRect title = row.TakeLeft(row.W * _headingShare, out ImRect reveal);

		if (awards.All(award => award.Kind.Tier != TrophyTier.Mythic))
		{
			UiWidgets.Heading(gui, row, heading);
			return;
		}

		UiWidgets.Heading(gui, title, heading);
		MythicSwitch.Draw(gui, reveal);
	}

	/// <summary>How tall <see cref="DrawInfo" /> is: two lines.</summary>
	public static float InfoHeight(ImGui gui)
	{
		return gui.GetRowHeight() * 2.2f;
	}

	/// <summary>
	///     The line under the cards for the trophy under the pointer or the focus: its name, tier and how to earn it,
	///     and under that what the run did. Without one, how to get there.
	/// </summary>
	public static void DrawInfo(ImGui gui, ImRect rect, RunAward award)
	{
		float text = gui.Style.Layout.TextSize;
		ImRect upper = new(rect.X, rect.Center.y, rect.W, rect.H * 0.5f);
		ImRect lower = new(rect.X, rect.Y, rect.W, rect.H * 0.5f);

		if (award == null)
		{
			UiText.Centre(gui, "Point at a card to read what it means", Color.Style.Text.Muted, rect, text * 0.9f);
			return;
		}

		string tier = award.Kind.Tier.ToString().ToUpperInvariant();
		bool secret = award.Kind.Hidden && award != _turned;
		string title = secret ? award.Kind.ShownTitle : award.Title;
		string howTo = secret ? award.Kind.ShownHowTo : award.Kind.HowTo;
		string run = secret ? "" : $"Your hunt: {award.Value} {award.Caption} {award.Detail}".Trim();

		UiText.Draw(gui, $"{title}  -  {tier}  -  {howTo}",
			TrophyCatalog.ColorOf(award.Kind.Tier), upper,
			text, 0.5f);
		UiText.Draw(gui, run, Color.Style.Text.Strong, lower, text * 0.9f, 0.5f);
	}

	/// <summary>
	///     The trophy of <paramref name="awards" /> big over its card: the one under the pointer, or with the
	///     controller the one A opened, as long as the focus stays on it. A page with several rows of cards asks each
	///     row, and only the row holding the card A opened can close it.
	/// </summary>
	public static void Zoom(ImGui gui, ImRect rect, RunAward pointed, IReadOnlyList<RunAward> awards)
	{
		if (pointed != _zoomed && awards.Contains(_zoomed))
		{
			_zoomed = null;
		}

		if (pointed != _turned && awards.Contains(_turned))
		{
			_turned = null;
		}

		RunAward big = UiFocus.PadInUse ? _zoomed : pointed;

		if (big == null || !awards.Contains(big))
		{
			return;
		}

		float turned = big == _turned ? Mathf.Clamp01((Time.unscaledTime - _turnedAt) / _turnSeconds) : 0f;

		TrophyCard.ShowAward(gui, rect, big, UiMotion.Ease(turned));
	}

	/// <summary>
	///     A press on a card. With the controller the first A opens it big and the next leads on; a click leads on
	///     at once. Says whether it leads on.
	/// </summary>
	public static bool LeadsOn(RunAward award)
	{
		if (UiFocus.PadInUse && _zoomed != award)
		{
			_zoomed = award;
			return false;
		}

		_zoomed = null;

		return true;
	}

	/// <summary>
	///     A press on a mythic nobody may read turns it over, big, and the next one turns it back. Says whether the press
	///     was one: it never leads on to its levels.
	/// </summary>
	private static bool Turns(RunAward award)
	{
		if (!award.Kind.Hidden)
		{
			return false;
		}

		_turned = _turned == award ? null : award;
		_turnedAt = Time.unscaledTime;
		_zoomed = award;

		return true;
	}

	/// <summary>
	///     The levels' pictures in their place: one fills it, two or three stand side by side, four share it as a
	///     square. With more than four, the last square says how many more there are.
	/// </summary>
	public static void DrawPictures(ImGui gui, ImRect area, IReadOnlyList<string> levelUids, float radius)
	{
		int count = levelUids.Count;

		if (count == 0)
		{
			return;
		}

		if (count < _maxPictures)
		{
			DrawSideBySide(gui, area, levelUids, radius);
			return;
		}

		DrawSquare(gui, area, levelUids, radius);
	}

	private static void DrawSideBySide(ImGui gui, ImRect area, IReadOnlyList<string> levelUids, float radius)
	{
		float gap = gui.Style.Layout.Spacing * 0.5f;
		float width = (area.W - gap * (levelUids.Count - 1)) / levelUids.Count;

		for (int i = 0; i < levelUids.Count; i++)
		{
			ImRect slice = new(area.X + i * (width + gap), area.Y, width, area.H);

			UiThumbnail.Draw(gui, slice, levelUids[i], radius);
		}
	}

	private static void DrawSquare(ImGui gui, ImRect area, IReadOnlyList<string> levelUids, float radius)
	{
		float gap = gui.Style.Layout.Spacing * 0.5f;
		float width = (area.W - gap) * 0.5f;
		float height = (area.H - gap) * 0.5f;
		int more = levelUids.Count - _maxPictures;

		for (int i = 0; i < _maxPictures; i++)
		{
			float x = area.X + i % 2 * (width + gap);
			float top = area.Top - i / 2 * (height + gap);
			ImRect quarter = new(x, top - height, width, height);

			UiThumbnail.Draw(gui, quarter, levelUids[i], radius);
		}

		if (more <= 0)
		{
			return;
		}

		ImRect last = new(area.X + width + gap, area.Y, width, height);

		gui.Canvas.Rect(last, Color.Style.Surface.Shade, radius);
		UiText.Centre(gui, $"+{UiNumbers.Text(more + 1)}", Color.Style.Text.Strong, last, gui.Style.Layout.TextSize);
	}

	private static void Refocus(RunAward award, RunAward refocus)
	{
		if (!ReferenceEquals(award, refocus))
		{
			return;
		}

		UiFocus.FocusLast();
	}

	/// <summary>As many columns as fit, but never more than there are cards.</summary>
	/// <summary>As many cards side by side as the width has room for, at least one.</summary>
	private static int Columns(float width, float gap, float cardWidth, int count)
	{
		int fit = Mathf.FloorToInt((width + gap) / (cardWidth + gap));

		return Mathf.Max(1, Mathf.Min(fit, count));
	}
}
