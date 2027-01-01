using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Cards;

/// <summary>
///     The three cards over the last level played, dealt one after the other. The player has to pick one; it stays up
///     with the pick until the next level comes.
/// </summary>
public class CardOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Cards";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	/// <summary>How tall a card is on the screen, and its shape.</summary>
	private const float _cardHeight = 0.5f;

	private const float _cardShape = 0.7f;

	/// <summary>How much of the screen the three may take side by side, and the room between two, in margins.</summary>
	private const float _rowWidth = 0.9f;

	private const float _gap = 2.5f;

	/// <summary>The lines above and below the cards, in rows, and the sizes of their text.</summary>
	private const float _titleRows = 2f;

	private const float _textRows = 1.4f;

	private const float _titleSize = 1.8f;

	private const float _textSize = 1.15f;

	/// <summary>How long a card takes to come in, and how much later the next one starts.</summary>
	private const float _dealSeconds = 0.35f;

	private const float _dealStep = 0.15f;

	private const string _waiting = "Getting the next level ready...";

	private List<HuntCard> _dealt = [];

	private bool _focus;

	private bool _folded;

	private bool _good;

	/// <summary>The cards already in play for the next level, in one line. Null without any.</summary>
	private string _inPlay;

	/// <summary>How many levels each dealt card counts for, kept as the pick itself can use up a double.</summary>
	private List<int> _levels = [];

	private bool _mouseOverWindow;

	/// <summary>What <see cref="PickAsync" /> waits for, or null while the screen is down.</summary>
	private TaskCompletionSource<HuntCard> _pick;

	private HuntCard _picked;

	/// <summary>What the player picks a card for.</summary>
	private string _question;

	private float _shownAt;

	/// <summary>How the levels went that the cards are for.</summary>
	private string _title;

	private readonly UiFoldedWindow _small = new("ATH Cards Folded", UiIcon.LayersFull, 6.5f);

	public bool Visible => _pick != null;

	/// <summary>Whether the cards cover the screen. Escape folds them into a small button, and the hunt waits for the pick.</summary>
	public bool Open => Visible && !_folded;

	/// <summary>Whether all cards are in. Before that no press counts, so one meant for the race picks nothing.</summary>
	private bool AllIn => Progress(_dealt.Count - 1) >= 1f;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		if (_folded)
		{
			Unfold(_small.Clicked(gui, "Pick a Card"));
			return;
		}

		if (GameStateObserver.IsGamePaused)
		{
			return;
		}

		if (Input.GetKeyDown(KeyCode.Escape))
		{
			_folded = true;
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"CardOverlay: Draw failed, picking the first card: {e.Message}\n{e.StackTrace}");
			_pick?.TrySetResult(_dealt[0]);
			_pick = null;
		}
	}

	/// <summary>Back over the screen, and over the game's pause menu, which had the mouse meanwhile.</summary>
	private void Unfold(bool clicked)
	{
		if (!clicked)
		{
			return;
		}

		_folded = false;
		_focus = true;
		Plugin.Instance.Services.PauseMenu.Close();
		UiFocus.Reset();
	}

	/// <summary>Shows the cards and waits for the pick. Null when the level went away before there was one.</summary>
	public Task<HuntCard> PickAsync(bool good, string title, string question, List<HuntCard> dealt, CardHand hand,
		int next)
	{
		_good = good;
		_title = title;
		_question = question;
		_dealt = dealt;
		_levels = dealt.Select(hand.LevelsOf).ToList();
		_inPlay = InPlayText(hand, next);
		_picked = null;
		_folded = false;
		_focus = true;
		_shownAt = Time.unscaledTime;
		_pick = new TaskCompletionSource<HuntCard>(TaskCreationOptions.RunContinuationsAsynchronously);
		UiFocus.Reset();
		Plugin.Instance.Services.Sounds.Question();

		return _pick.Task;
	}

	public void Hide()
	{
		_pick?.TrySetResult(null);
		_pick = null;
	}

	private void Draw(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		ImStyleWindow previous = gui.Style.Window;

		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;
		gui.Style.Window.Box.BorderRadius = 0f;

		try
		{
			DrawWindow(gui, screen);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	private void DrawWindow(ImGui gui, ImRect screen)
	{
		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, screen, _windowFlags))
		{
			return;
		}

		UiFocus.Begin(gui);

		try
		{
			DrawContent(gui, screen);
		}
		finally
		{
			UiFocus.End(gui);
			gui.EndWindow();
		}
	}

	/// <summary>The game dimmed, how the level went, the cards, and under them the ones already in play.</summary>
	private void DrawContent(ImGui gui, ImRect screen)
	{
		float row = gui.GetRowHeight();
		float text = gui.Style.Layout.TextSize;
		float margin = UiMetrics.Margin(gui);
		float gap = margin * _gap;
		float height = Mathf.Min(screen.H * _cardHeight, (screen.W * _rowWidth - gap * 2f) / 3f / _cardShape);
		float width = height * _cardShape;
		float all = width * _dealt.Count + gap * (_dealt.Count - 1);
		ImRect cards = new(screen.Center.x - all * 0.5f, screen.Center.y - height * 0.5f, all, height);
		UiColumn above = new(new ImRect(screen.X, cards.Top + gap, screen.W, row * (_titleRows + _textRows)), row);
		UiColumn below = new(new ImRect(screen.X, screen.Y, screen.W, cards.Y - gap - screen.Y), row);

		gui.Canvas.Rect(screen, Color.Style.Surface.Backdrop);
		UiText.Centre(gui, UiScreen.Spaced(_title), Accent(_good), above.Row(_titleRows),
			text * _titleSize);
		UiText.Centre(gui, _question, Color.Style.Text.Default, above.Row(_textRows), text * _textSize);

		for (int index = 0; index < _dealt.Count; index++)
		{
			DrawCard(gui, new ImRect(cards.X + index * (width + gap), cards.Y, width, height), index);
		}

		DrawLine(gui, below.Row(_textRows), text * _textSize);

		if (_picked != null)
		{
			return;
		}

		ButtonHints.Draw(gui, screen, null, UiFocus.PadInUse ? null : "Hide");
	}

	/// <summary>One card on its way in from below, or in its place and ready to be picked.</summary>
	private void DrawCard(ImGui gui, ImRect rect, int index)
	{
		float progress = UiMotion.Ease(Progress(index));
		HuntCard card = _dealt[index];

		if (progress <= 0f)
		{
			return;
		}

		ImRect place = new(rect.X, rect.Y - rect.H * (1f - progress), rect.W, rect.H);
		float shown = _picked == null || _picked == card ? progress : CardFace.Passed;

		if (!AllIn || _picked != null)
		{
			CardFace.Draw(gui, place, card, _levels[index], 0f, shown);
			return;
		}

		FocusFirst();

		uint id = gui.GetNextControlId();
		bool focused = UiFocus.Register(id, rect);
		bool pressed = gui.InvisibleButton(id, rect) || UiFocus.Accepted(id);
		bool pointed = focused || (!UiFocus.Active && gui.IsControlHovered(id));

		CardFace.Draw(gui, place, card, _levels[index], UiMotion.Hover(id, pointed), shown);

		if (!pressed)
		{
			return;
		}

		Pick(card);
	}

	private void Pick(HuntCard card)
	{
		_picked = card;
		Plugin.Instance.Services.Sounds.Stamp();
		_pick.TrySetResult(card);
	}

	/// <summary>The cards already in play, and once one is picked that the next level is on its way.</summary>
	private void DrawLine(ImGui gui, ImRect row, float size)
	{
		string line = _picked == null ? _inPlay : _waiting;

		if (line == null)
		{
			return;
		}

		UiText.Centre(gui, line, Color.Style.Text.Default, row, UiText.Fit(gui, line, size, row.W * _rowWidth));
	}

	/// <summary>Puts the focus on the first card, once.</summary>
	private void FocusFirst()
	{
		if (!_focus)
		{
			return;
		}

		_focus = false;
		UiFocus.FocusNext();
	}

	private float Progress(int index)
	{
		return Mathf.Clamp01((Time.unscaledTime - _shownAt - index * _dealStep) / _dealSeconds);
	}

	private static string InPlayText(CardHand hand, int next)
	{
		List<string> cards = hand.On(next).Select(active => $"{active.Card.Name} ({active.LeftOn(next)})").ToList();

		if (hand.DoublesLeft > 0)
		{
			cards.Add($"{HuntCards.DoubleDown.Name} ({hand.DoublesLeft})");
		}

		return cards.Count == 0 ? null : "Still in play: " + string.Join(", ", cards);
	}

	private static Color32 Accent(bool good)
	{
		return good ? Color.Style.Status.Positive : Color.Style.Status.Bad;
	}
}
