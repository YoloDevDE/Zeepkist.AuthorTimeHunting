using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The run's trophies at the start of the recap, a tier at a time from Common up to Mythic: the tier's name, then
///     its cards one after another, held a while before the next tier comes. Legendary and Mythic come in a
///     spotlight: the page goes dark and the tier's color turns behind the cards in rays.
/// </summary>
public class TrophyReveal
{
	/// <summary>The time between two cards of a tier starting to appear.</summary>
	private const float _stepSeconds = 0.4f;

	/// <summary>How long one card takes to fade in and settle.</summary>
	private const float _appearSeconds = 0.35f;

	/// <summary>How long a tier stays once its last card has come.</summary>
	private const float _holdSeconds = 3.5f;

	/// <summary>How long a Legendary tier's spotlight plays before its cards come.</summary>
	private const float _spotlightSeconds = 1.4f;

	private const int _maxColumns = 6;

	private const float _titleSize = 2f;

	/// <summary>The heading's rows: the tier's name and the count under it.</summary>
	private const float _headingRows = 3.2f;

	/// <summary>The rows under the cards: the trophy's line, what comes next with its bar, and the tiers' dots.</summary>
	private const float _footRows = 5f;

	/// <summary>How fast the spotlight's rays turn, in degrees a second.</summary>
	private const float _raySpeed = 12f;

	/// <summary>Half a ray's width, in degrees.</summary>
	private const float _rayHalfWidth = 4f;

	/// <summary>
	///     Mythic's entrance, on the climax of its music: how long the white flash takes to fade, and how long and how
	///     far the page shakes, as a share of the row.
	/// </summary>
	private const float _flashSeconds = 0.35f;

	private const float _shakeSeconds = 0.5f;

	private const float _shakeRows = 0.25f;

	/// <summary>How many rays Epic's shimmer turns behind its cards: fewer and fainter than a spotlight's.</summary>
	private const int _shimmerRays = 8;

	private static readonly Vector2[] _corners = new Vector2[3];

	private readonly HudSounds _sounds;

	private readonly List<List<RunAward>> _tiers = [];

	/// <summary>How many cards of the tier on show have had their cling.</summary>
	private int _announced;

	/// <summary>How long a card of the tier on show was pointed at: the tier waits that much longer.</summary>
	private float _held;

	/// <summary>The card under the pointer or the focus this frame, and where it is; null for none.</summary>
	private RunAward _pointed;

	private ImRect _pointedRect;

	/// <summary>A card of the tier on show was pressed this frame: the next tier comes.</summary>
	private bool _pressed;

	private float _shownAt;

	/// <summary>How many clings the reveal has played, each a step higher.</summary>
	private int _steps;

	private int _tier;

	public TrophyReveal(HudSounds sounds)
	{
		_sounds = sounds;
	}

	/// <summary>Every tier has been on show.</summary>
	public bool Done => _tier >= _tiers.Count;

	public void Start(IReadOnlyList<RunAward> awards)
	{
		_tiers.Clear();
		_tiers.AddRange(awards.Where(award => award.Kind.Tier != TrophyTier.Stats).GroupBy(award => award.Kind.Tier)
			.OrderBy(tier => tier.Key)
			.Select(tier => tier.ToList()));
		_steps = 0;
		PrepareMythic();
		Show(0);
	}

	public void Next()
	{
		StopMythicIntro();
		Show(_tier + 1);
	}

	/// <summary>
	///     The tier on show in the middle of the page. It moves on by itself once it has been held long enough, and
	///     waits while a card is pointed at, so it can be read.
	/// </summary>
	public void Draw(ImGui gui, ImRect page)
	{
		if (Done)
		{
			return;
		}

		List<RunAward> awards = _tiers[_tier];
		TrophyTier tier = awards[0].Kind.Tier;
		float progress = (Time.unscaledTime - _shownAt - _held) / TierSeconds(tier, awards.Count);
		float since = Time.unscaledTime - _shownAt - Hush(tier);
		float cards = since - CardsDelay(tier);

		if (progress >= 1f)
		{
			Next();
			return;
		}

		if (since < 0f)
		{
			DrawSunrise(gui, page, (Time.unscaledTime - _shownAt) / Hush(tier));
			return;
		}

		ImRect stage = Shaken(gui, page, tier, since);
		int columns = Columns(gui, stage, awards.Count);
		ImRect grid = Grid(gui, stage, awards.Count, columns);
		ImRect heading = new(stage.X, grid.Top, stage.W, gui.GetRowHeight() * _headingRows);

		_pointed = null;
		DrawSpotlight(gui, page, tier, since);
		DrawHeading(gui, heading, awards, since);
		Announce(DrawCards(gui, grid, awards, cards, columns));
		DrawFoot(gui, stage, grid, tier, progress);
		DrawFlash(gui, page, tier, since);
		AwardsPanel.Zoom(gui, _pointedRect, _pointed);
		Hold();

		if (!_pressed)
		{
			return;
		}

		Next();
	}

	private void Show(int tier)
	{
		_tier = tier;
		_shownAt = Time.unscaledTime;
		_announced = 0;
		_held = 0f;
		_pressed = false;

		if (Done)
		{
			return;
		}

		PlayTierSound(_tiers[_tier][0].Kind.Tier);
	}

	/// <summary>A recap with a Mythic tier gets its music ready now, while the first tiers play, not when it starts.</summary>
	private void PrepareMythic()
	{
		if (_tiers.Count == 0 || _tiers[_tiers.Count - 1][0].Kind.Tier != TrophyTier.Mythic)
		{
			return;
		}

		_sounds.PrepareMythic();
	}

	/// <summary>Leaving a Mythic tier before its climax stops its music; after the climax it may ring out.</summary>
	private void StopMythicIntro()
	{
		if (Done || _tiers[_tier][0].Kind.Tier != TrophyTier.Mythic)
		{
			return;
		}

		if (Time.unscaledTime - _shownAt >= HudSounds.MythicClimaxSeconds)
		{
			return;
		}

		_sounds.StopMythic();
	}

	/// <summary>Each tier comes in with a sound of its own, grander the rarer it is.</summary>
	private void PlayTierSound(TrophyTier tier)
	{
		switch (tier)
		{
			case TrophyTier.Mythic:
				_sounds.MythicReveal();
				return;
			case TrophyTier.Legendary:
				_sounds.LegendaryReveal();
				return;
			case TrophyTier.Epic:
				_sounds.EpicReveal();
				return;
			case TrophyTier.Rare:
				_sounds.RareReveal();
				return;
			case TrophyTier.Uncommon:
				_sounds.UncommonReveal();
				return;
			default:
				_sounds.CommonReveal();
				return;
		}
	}

	/// <summary>How long a tier stays: its spotlight, its cards coming one after another, and the hold after them.</summary>
	private static float TierSeconds(TrophyTier tier, int cards)
	{
		return Hush(tier) + CardsDelay(tier) + _stepSeconds * (cards - 1) + _appearSeconds + Held(tier);
	}

	/// <summary>How long a tier stays once its cards are on: Mythic's until its finale's last hit has rung.</summary>
	private static float Held(TrophyTier tier)
	{
		if (tier != TrophyTier.Mythic)
		{
			return _holdSeconds;
		}

		return HudSounds.MythicFinalHitSeconds - HudSounds.MythicClimaxSeconds + _holdSeconds;
	}

	private void Hold()
	{
		if (_pointed == null)
		{
			return;
		}

		_held += Time.unscaledDeltaTime;
	}

	/// <summary>Under the cards: the line of the card pointed at, what comes next with a bar filling up to it, the dots.</summary>
	private void DrawFoot(ImGui gui, ImRect page, ImRect grid, TrophyTier tier, float progress)
	{
		float row = gui.GetRowHeight();
		float gap = gui.Style.Layout.Spacing * 2f;
		float infoHeight = AwardsPanel.InfoHeight(gui);
		ImRect info = new(page.X, grid.Y - gap - infoHeight, page.W, infoHeight);
		ImRect next = new(page.X, info.Y - gap - row, page.W, row);

		AwardsPanel.DrawInfo(gui, info, _pointed);
		DrawNext(gui, next, grid.W, tier, progress);
		DrawDots(gui, page, next.Y - gap);
	}

	/// <summary>What comes after this tier, and a bar under it filling up until it does. Held while a card is pointed at.</summary>
	private void DrawNext(ImGui gui, ImRect rect, float width, TrophyTier tier, float progress)
	{
		float text = gui.Style.Layout.TextSize;
		float thickness = text * 0.35f;
		string label = _pointed != null ? "HELD WHILE YOU READ" : $"NEXT: {NextName()}";
		ImRect words = new(rect.X, rect.Y + thickness * 2f, rect.W, rect.H - thickness * 2f);
		ImRect track = new(rect.Center.x - width * 0.5f, rect.Y, width, thickness);

		UiText.Centre(gui, label, Color.Style.Text.Muted, words, text * 0.75f);
		gui.Canvas.Rect(track, Color.Style.Surface.Track, thickness * 0.5f);
		gui.Canvas.Rect(new ImRect(track.X, track.Y, track.W * Mathf.Clamp01(progress), track.H),
			TrophyCatalog.ColorOf(tier), thickness * 0.5f);
	}

	/// <summary>What comes after this tier. A Mythic tier is never given away: until it is on, it is the recap.</summary>
	private string NextName()
	{
		if (_tier + 1 >= Announced())
		{
			return "THE RECAP";
		}

		return _tiers[_tier + 1][0].Kind.Tier.ToString().ToUpperInvariant();
	}

	/// <summary>How many tiers may be shown as coming: all of them, but a Mythic one not on yet.</summary>
	private int Announced()
	{
		bool hidden = _tiers[_tiers.Count - 1][0].Kind.Tier == TrophyTier.Mythic && _tier < _tiers.Count - 1;

		return hidden ? _tiers.Count - 1 : _tiers.Count;
	}

	/// <summary>The wait before a tier: only Mythic waits in the dark, for the climax of its music.</summary>
	private static float Hush(TrophyTier tier)
	{
		return tier == TrophyTier.Mythic ? HudSounds.MythicClimaxSeconds : 0f;
	}

	/// <summary>How long a tier's cards wait once it is on: Legendary's spotlight first, Mythic's come on the climax.</summary>
	private static float CardsDelay(TrophyTier tier)
	{
		return tier == TrophyTier.Legendary ? _spotlightSeconds : 0f;
	}

	/// <summary>
	///     Mythic's intro while its music builds: the whole screen dark, the buttons too, and the tier's color rising
	///     from the bottom like a sun, <paramref name="rise" /> going from 0 to 1 up to the climax.
	/// </summary>
	private static void DrawSunrise(ImGui gui, ImRect page, float rise)
	{
		float risen = Mathf.Clamp01(rise);
		ImRect screen = UiScreen.Full(gui);
		Vector2 sun = new(screen.Center.x, screen.Y + screen.H * 0.5f * risen);

		gui.Canvas.PushOrder(gui.Canvas.GetOrder() + 1);
		gui.Canvas.PushNoClipRect();
		gui.Canvas.PushNoRectMask();

		try
		{
			gui.Canvas.Rect(screen, new Color32(0, 0, 0, 245));
			DrawGlow(gui, sun, Mathf.Min(screen.W, screen.H) * (0.1f + 0.35f * risen),
				TrophyCatalog.ColorOf(TrophyTier.Mythic), 0.3f + 0.7f * risen);
		}
		finally
		{
			gui.Canvas.PopRectMask();
			gui.Canvas.PopClipRect();
			gui.Canvas.PopOrder();
		}
	}

	/// <summary>The page shaking as Mythic bursts in, calming down in half a second; every other tier stands still.</summary>
	private static ImRect Shaken(ImGui gui, ImRect page, TrophyTier tier, float since)
	{
		if (tier != TrophyTier.Mythic || since >= _shakeSeconds)
		{
			return page;
		}

		float reach = gui.GetRowHeight() * _shakeRows * (1f - since / _shakeSeconds);

		return new ImRect(page.X + Mathf.Sin(since * 90f) * reach, page.Y + Mathf.Cos(since * 70f) * reach, page.W, page.H);
	}

	/// <summary>The white flash Mythic bursts in with, fading out over the cards.</summary>
	private static void DrawFlash(ImGui gui, ImRect page, TrophyTier tier, float since)
	{
		if (tier != TrophyTier.Mythic || since >= _flashSeconds)
		{
			return;
		}

		gui.Canvas.Rect(page, new Color32(255, 255, 255, (byte)(200 * (1f - since / _flashSeconds))));
	}

	private static bool Special(TrophyTier tier)
	{
		return tier >= TrophyTier.Legendary;
	}

	/// <summary>As many columns as there are cards, as many as fit across the page, and six at most.</summary>
	private static int Columns(ImGui gui, ImRect page, int count)
	{
		float gap = gui.Style.Layout.Spacing * 2f;
		int fit = Mathf.FloorToInt((page.W + gap) / (TrophyCard.Width(gui) + gap));

		return Mathf.Clamp(Mathf.Min(count, fit), 1, _maxColumns);
	}

	/// <summary>
	///     The cards' place: <paramref name="columns" /> across, the heading over them and the foot under
	///     them, all centered.
	/// </summary>
	private static ImRect Grid(ImGui gui, ImRect page, int count, int columns)
	{
		float gap = gui.Style.Layout.Spacing * 2f;
		int rows = (count + columns - 1) / columns;
		float width = columns * TrophyCard.Width(gui) + (columns - 1) * gap;
		float height = rows * TrophyCard.Height(gui) + (rows - 1) * gap;
		float heading = gui.GetRowHeight() * _headingRows;
		float foot = gui.GetRowHeight() * _footRows;
		float top = Mathf.Min(page.Top, page.Center.y + (heading + height + foot) * 0.5f) - heading;

		return new ImRect(page.Center.x - width * 0.5f, top - height, width, height);
	}

	/// <summary>The tier's name in its color, and how many of it the run earned under it.</summary>
	private static void DrawHeading(ImGui gui, ImRect rect, List<RunAward> awards, float since)
	{
		TrophyTier tier = awards[0].Kind.Tier;
		float text = gui.Style.Layout.TextSize;
		float row = gui.GetRowHeight();
		float opacity = Mathf.Clamp01(since / 0.3f);
		string count = awards.Count == 1 ? "1 TROPHY" : $"{awards.Count} TROPHIES";
		ImRect name = new(rect.X, rect.Top - row * _titleSize * 1.2f, rect.W, row * _titleSize * 1.2f);

		UiText.Centre(gui, UiScreen.Spaced(tier.ToString().ToUpperInvariant()),
			Faded(TrophyCatalog.ColorOf(tier), opacity), name, text * _titleSize);
		UiText.Centre(gui, count, Faded(Color.Style.Text.Muted, opacity), new ImRect(rect.X, name.Y - row, rect.W, row),
			text * 0.9f);
	}

	/// <summary>Every card that has started to appear, one after another. Says how many that is.</summary>
	private int DrawCards(ImGui gui, ImRect grid, List<RunAward> awards, float since, int columns)
	{
		float gap = gui.Style.Layout.Spacing * 2f;
		float width = TrophyCard.Width(gui);
		float height = TrophyCard.Height(gui);
		int shown = 0;

		for (int i = 0; i < awards.Count; i++)
		{
			float appear = Mathf.Clamp01((since - i * _stepSeconds) / _appearSeconds);

			if (appear <= 0f)
			{
				continue;
			}

			shown++;

			float x = grid.X + i % columns * (width + gap);
			float top = grid.Top - i / columns * (height + gap);
			ImRect rect = new(x, top - height, width, height);
			CardState state = TrophyCard.DrawAward(gui, rect, awards[i], UiMotion.Ease(appear));

			_pressed |= state == CardState.Pressed;
			_pointed = state == CardState.Idle ? _pointed : awards[i];
			_pointedRect = state == CardState.Idle ? _pointedRect : rect;
		}

		return shown;
	}

	/// <summary>The cling for each card the moment it comes, a step higher every time.</summary>
	private void Announce(int shown)
	{
		if (shown <= _announced)
		{
			return;
		}

		_sounds.Award(_steps);
		_steps++;
		_announced = shown;
	}

	/// <summary>One dot for each tier, its top at <paramref name="top" />: the ones shown in their color, the rest dim.</summary>
	private void DrawDots(ImGui gui, ImRect page, float top)
	{
		int count = Announced();
		float dot = gui.Style.Layout.TextSize * 0.5f;
		float width = count * dot * 2f - dot;
		float y = Mathf.Max(page.Y, top - dot);

		for (int i = 0; i < count; i++)
		{
			ImRect rect = new(page.Center.x - width * 0.5f + i * dot * 2f, y, dot, dot);
			Color32 colour = i <= _tier ? TrophyCatalog.ColorOf(_tiers[i][0].Kind.Tier) : Color.Style.Surface.Track;

			gui.Canvas.Rect(rect, colour, dot * 0.5f);
		}
	}

	/// <summary>
	///     The page goes dark, the tier's color turns behind it in rays, and a glow sits in the middle. Epic gets
	///     only the shimmer: its color glowing and slowly turning behind the cards, the page left as it is.
	/// </summary>
	private static void DrawSpotlight(ImGui gui, ImRect page, TrophyTier tier, float since)
	{
		if (tier == TrophyTier.Epic)
		{
			DrawShimmer(gui, page, since);
			return;
		}

		if (!Special(tier))
		{
			return;
		}

		Color32 colour = TrophyCatalog.ColorOf(tier);
		float dim = UiMotion.Ease(Mathf.Clamp01(since / 0.6f));
		float pulse = 1f + Mathf.Sin(since * 3f) * 0.06f;
		float length = new Vector2(page.W, page.H).magnitude;

		if (tier == TrophyTier.Mythic)
		{
			DrawScreenDark(gui);
			DrawRainbowRays(gui, page.Center, length, since);
			DrawGlow(gui, page.Center, Mathf.Min(page.W, page.H) * 0.45f * pulse, colour, 1f);
			return;
		}

		gui.Canvas.Rect(page, new Color32(0, 0, 0, (byte)(150 * dim)));
		DrawRays(gui, page.Center, length, colour, since, dim, 12);
		DrawGlow(gui, page.Center, Mathf.Min(page.W, page.H) * 0.45f * pulse * dim, colour, dim);
	}

	/// <summary>Epic's purple behind the cards: a soft glow breathing in and out, and faint rays turning slowly.</summary>
	private static void DrawShimmer(ImGui gui, ImRect page, float since)
	{
		Color32 colour = TrophyCatalog.ColorOf(TrophyTier.Epic);
		float fade = UiMotion.Ease(Mathf.Clamp01(since / 0.6f));
		float breathe = 0.75f + 0.25f * Mathf.Sin(since * 2.2f);
		float length = new Vector2(page.W, page.H).magnitude * 0.6f;

		DrawRays(gui, page.Center, length, colour, since * 0.6f, fade * 0.5f * breathe, _shimmerRays);
		DrawGlow(gui, page.Center, Mathf.Min(page.W, page.H) * 0.4f * breathe, colour, fade * breathe);
	}

	/// <summary>The whole screen dark behind Mythic's cards, the header too; the buttons, drawn later, stay on top.</summary>
	private static void DrawScreenDark(ImGui gui)
	{
		gui.Canvas.PushNoClipRect();
		gui.Canvas.PushNoRectMask();

		try
		{
			gui.Canvas.Rect(UiScreen.Full(gui), new Color32(0, 0, 0, 215));
		}
		finally
		{
			gui.Canvas.PopRectMask();
			gui.Canvas.PopClipRect();
		}
	}

	/// <summary>Mythic's rays: every one its own color, all of them turning through the rainbow.</summary>
	private static void DrawRainbowRays(ImGui gui, Vector2 center, float length, float since)
	{
		const int count = 18;
		float half = _rayHalfWidth * Mathf.Deg2Rad;

		for (int i = 0; i < count; i++)
		{
			float angle = (since * _raySpeed * 1.5f + i * 360f / count) * Mathf.Deg2Rad;
			Color ray = Color.HSVToRGB(Mathf.Repeat((float)i / count + since * 0.15f, 1f), 0.75f, 1f);

			ray.a = 0.22f;
			_corners[0] = center;
			_corners[1] = center + new Vector2(Mathf.Cos(angle - half), Mathf.Sin(angle - half)) * length;
			_corners[2] = center + new Vector2(Mathf.Cos(angle + half), Mathf.Sin(angle + half)) * length;
			gui.Canvas.ConvexFill(_corners, ray);
		}
	}

	private static void DrawRays(ImGui gui, Vector2 center, float length, Color32 colour, float since, float dim,
		int count)
	{
		Color32 ray = Faded(colour, 0.16f * dim);
		float half = _rayHalfWidth * Mathf.Deg2Rad;

		for (int i = 0; i < count; i++)
		{
			float angle = (since * _raySpeed + i * 360f / count) * Mathf.Deg2Rad;

			_corners[0] = center;
			_corners[1] = center + new Vector2(Mathf.Cos(angle - half), Mathf.Sin(angle - half)) * length;
			_corners[2] = center + new Vector2(Mathf.Cos(angle + half), Mathf.Sin(angle + half)) * length;
			gui.Canvas.ConvexFill(_corners, ray);
		}
	}

	/// <summary>
	///     Circles laid over each other, so the color is strongest in the middle and fades out. Imui fails on a
	///     circle too small to have corners, so the first frames draw no glow.
	/// </summary>
	private static void DrawGlow(ImGui gui, Vector2 center, float radius, Color32 colour, float dim)
	{
		const int layers = 6;

		if (radius < layers)
		{
			return;
		}

		for (int i = 0; i < layers; i++)
		{
			gui.Canvas.Circle(center, radius * (1f - (float)i / layers), Faded(colour, 0.07f * dim));
		}
	}

	private static Color32 Faded(Color32 colour, float opacity)
	{
		colour.a = (byte)(colour.a * opacity);

		return colour;
	}
}
