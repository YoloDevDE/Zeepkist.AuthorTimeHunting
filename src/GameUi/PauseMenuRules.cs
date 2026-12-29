using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     The rules of the hunt under its buttons in the game's pause menu: the gamemode with its code, big enough to read
///     on a stream, and a colorful tile for every rule.
/// </summary>
public class PauseMenuRules : IZeepGUIDrawer
{
	private const int _columns = 2;

	/// <summary>How tall the banner and a row of tiles are, in lines.</summary>
	private const float _bannerLines = 3.4f;

	private const float _tileLines = 1.9f;

	/// <summary>The biggest a line gets, as a share of the card's width, so a few rules do not blow up.</summary>
	private const float _lineShare = 0.08f;

	private const float _padShare = 0.03f;

	/// <summary>How much of the banner's height the name and the target take each. The code has the rest.</summary>
	private const float _smallShare = 0.28f;

	private const float _textShare = 0.85f;

	private const string _customName = "Custom Gamemode";

	private string _code;

	private bool _failed;

	private string _name;

	private List<ReportRow> _rules;

	private RunSettings _settings;

	private bool _shown;

	/// <summary>When the card came up, which the hop along its tiles starts from.</summary>
	private float _shownAt;

	public void OnZeepGUI(ImGui gui)
	{
		PauseMenuButtons menu = Plugin.Instance.Services.PauseMenu;
		RectTransform room = menu.RulesRoom;

		if (room == null || menu.ActiveRun == null)
		{
			_shown = false;
			_failed = false;
			return;
		}

		if (_failed)
		{
			return;
		}

		try
		{
			Read(menu.ActiveRun);
			DrawInFont(gui, room);
		}
		catch (Exception e)
		{
			_failed = true;
			Logger.LogError($"PauseMenuRules: Draw failed, leaving them out: {e.Message}\n{e.StackTrace}");
		}
	}

	/// <summary>
	///     The rules as the menu opens. A player in someone else's lobby only knows them by the host's code.
	/// </summary>
	private void Read(IHuntRun run)
	{
		if (_shown)
		{
			return;
		}

		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;
		AthCtx ctx = run.Ctx;

		_code = RunHudView.ForFrame(run)?.RuleCode;
		_settings = SettingsOf(registry, ctx);
		_rules = RuleRows.Shown(_settings);
		_name = registry.Recognize(_settings)?.DisplayName ?? _customName;
		_shownAt = Time.unscaledTime;
		_shown = true;
	}

	private RunSettings SettingsOf(GamemodeRegistry registry, AthCtx ctx)
	{
		if (!ctx.LobbyMovesOn || string.IsNullOrEmpty(_code))
		{
			return ctx.Settings;
		}

		return registry.ParseCode(_code) ?? ctx.Settings;
	}

	private void DrawInFont(ImGui gui, RectTransform room)
	{
		UiTheme.Read(gui);
		UiFont.Push(gui);

		try
		{
			Draw(gui, GameRects.OnScreen(gui, room, room.rect.min, room.rect.max));
		}
		finally
		{
			UiFont.Pop(gui);
		}
	}

	/// <summary>The card at the bottom of the room, as tall as its rules need.</summary>
	private void Draw(ImGui gui, ImRect room)
	{
		float pad = room.W * _padShare;
		int rows = RuleTiles.Rows(_rules.Count, _columns);
		float lines = _bannerLines + rows * _tileLines;
		float line = Mathf.Min((room.H - pad * 3f) / lines, room.W * _lineShare);
		ImRect card = new(room.X, room.Y, room.W, line * lines + pad * 3f);
		ImRect inner = card.WithPadding(pad);
		ImRect banner = new(inner.X, inner.Top - line * _bannerLines, inner.W, line * _bannerLines);
		Color32 back = Color.Style.Surface.Panel;

		back.a = byte.MaxValue;
		gui.Canvas.Rect(card, back, pad);
		DrawBanner(gui, banner);
		RuleTiles.DrawAll(gui, new ImRect(inner.X, inner.Y, inner.W, line * rows * _tileLines), _rules, _settings, _columns,
			_shownAt);
	}

	/// <summary>The target's medal, and beside it the gamemode, its code and the target.</summary>
	private void DrawBanner(ImGui gui, ImRect rect)
	{
		Color32 accent = MedalColours.Of(_settings.Goal);
		float pad = rect.H * 0.1f;
		float side = rect.H - pad * 2f;
		float small = side * _smallShare;
		ImRect medal = new(rect.X + pad, rect.Y + pad, side, side);
		ImRect words = new(medal.Right + pad, medal.Y, rect.Right - medal.Right - pad * 2f, side);
		ImRect name = new(words.X, words.Top - small, words.W, small);
		ImRect target = new(words.X, words.Y, words.W, small);
		ImRect code = new(words.X, target.Top, words.W, name.Y - target.Top);

		UiTile.Back(gui, rect, accent, UiTile.BannerTint, rect.H * 0.14f);
		UiWidgets.Medal(gui, medal, Plugin.Instance.Services.Medals.Of(_settings.Goal), accent);
		UiText.Draw(gui, _name, Color.Style.Text.Muted, name, small * _textShare, 0f);
		UiText.Draw(gui, _code, Color.Style.Text.Strong, code, code.H * _textShare, 0f);
		UiText.Draw(gui, RuleRows.Target(_settings), accent, target, small * _textShare, 0f);
	}
}
