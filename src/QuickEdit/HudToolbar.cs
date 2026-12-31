using System;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     A small toolbar at the HUD element picked in the HUD Editor: smaller, bigger, hide, put back, and More for all of its
///     settings. It stays where the element was while that is hidden, so the same button brings it back.
/// </summary>
public class HudToolbar : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH HUD Toolbar";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How much a press makes the element bigger or smaller, in percent.</summary>
	private const int _sizeStep = 5;

	/// <summary>How wide the size between its buttons and More are, in button heights.</summary>
	private const float _sizeWidth = 1.7f;

	private const float _moreWidth = 2.2f;

	private const float _opacity = 0.95f;

	private bool _mouseOverWindow;

	/// <summary>Where the toolbar was drawn last frame, or nothing while it is not there.</summary>
	private ImRect _rect;

	/// <summary>The element the toolbar is at, and where that was seen last.</summary>
	private HudTarget _target;

	private ImRect? _place;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		ModServices services = Plugin.Instance.Services;

		_rect = default;

		if (!services.AdjustUi.Picks || !services.HudPanel.Editing)
		{
			_place = null;
			return;
		}

		Follow(services.HudPanel.Target, services.QuickEditPicker.PlaceOf(services.HudPanel.Target));

		if (_place == null)
		{
			return;
		}

		try
		{
			Draw(gui, _place.Value);
		}
		catch (Exception e)
		{
			Logger.LogError($"HudToolbar: Draw failed: {e.Message}\n{e.StackTrace}");
		}
	}

	/// <summary>Whether <paramref name="pointer" /> is on the toolbar.</summary>
	public bool Covers(Vector2 pointer)
	{
		return _rect.Contains(pointer);
	}

	/// <summary>Stays at the last place of an element that does not show anymore, until another one is picked.</summary>
	private void Follow(HudTarget target, ImRect? place)
	{
		if (target != _target)
		{
			_place = null;
		}

		_target = target;
		_place = place ?? _place;
	}

	private void Draw(ImGui gui, ImRect element)
	{
		ConfigEntry<int> scale = HudWindowEditor.Scale(_target);
		bool hides = HudWindowEditor.Movable(_target);
		float button = UiMetrics.ButtonHeight(gui);
		float gap = gui.Style.Layout.InnerSpacing;
		float size = scale == null ? 0f : button * (2f + _sizeWidth) + gap * 3f;
		float hide = hides ? button + gap : 0f;
		float width = size + hide + button + gap + button * _moreWidth;

		_rect = Beside(gui, element, width + gui.Style.Window.ContentPadding.Horizontal,
			button + gui.Style.Window.ContentPadding.Vertical + 1f);

		bool open = true;
		ImStyleWindow style = UiWindow.Translucent(gui, _opacity);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, _rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			ImRect row = gui.AddLayoutRect(width, button);

			DrawSize(gui, new ImRect(row.X, row.Y, size, button), scale);
			DrawHide(gui, new ImRect(row.X + size, row.Y, button, button), hides);
			DrawReset(gui, new ImRect(row.X + size + hide, row.Y, button, button));
			DrawMore(gui, new ImRect(row.Right - button * _moreWidth, row.Y, button * _moreWidth, button));
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>Under the element, or over it where the screen ends, and never past the screen's sides.</summary>
	private static ImRect Beside(ImGui gui, ImRect element, float width, float height)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float gap = UiMetrics.Gap(gui);
		float under = element.Y - gap - height;
		float y = under < screen.Y ? Mathf.Min(element.Top + gap, screen.Top - height) : under;

		return new ImRect(Mathf.Clamp(element.Center.x - width * 0.5f, screen.X, screen.Right - width), y, width, height);
	}

	private static void DrawSize(ImGui gui, ImRect room, ConfigEntry<int> scale)
	{
		if (scale == null)
		{
			return;
		}

		float gap = gui.Style.Layout.InnerSpacing;
		ImRect smaller = new(room.X, room.Y, room.H, room.H);
		ImRect shown = new(smaller.Right + gap, room.Y, room.H * _sizeWidth, room.H);
		ImRect bigger = new(shown.Right + gap, room.Y, room.H, room.H);

		UiText.Centre(gui, $"{scale.Value}%", Color.Style.Text.Default, shown, gui.Style.Layout.TextSize);

		if (UiWidgets.Button(gui, smaller, "-"))
		{
			Resize(scale, -_sizeStep);
		}

		if (!UiWidgets.Button(gui, bigger, "+"))
		{
			return;
		}

		Resize(scale, _sizeStep);
	}

	private static void Resize(ConfigEntry<int> scale, int by)
	{
		scale.Value = Mathf.Clamp(scale.Value + by, PluginConfig.MinSizePercent, PluginConfig.MaxSizePercent);
	}

	/// <summary>The eye is green while the element shows and red while it is hidden.</summary>
	private void DrawHide(ImGui gui, ImRect rect, bool hides)
	{
		if (!hides)
		{
			return;
		}

		ConfigEntry<bool> shown = HudWindowEditor.Shown(_target);

		if (!UiWidgets.GlyphButton(gui, rect, UiIcon.Eye, shown.Value ? Color.Style.Status.Positive : Color.Style.Status.Bad,
			    true))
		{
			return;
		}

		shown.Value = !shown.Value;
	}

	private void DrawReset(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.GlyphButton(gui, rect, UiIcon.Restart, Color.Style.Action.Restart, true))
		{
			return;
		}

		HudWindowEditor.Reset(HudWindowEditor.Entries(_target));
	}

	private static void DrawMore(ImGui gui, ImRect rect)
	{
		if (!UiWidgets.Button(gui, rect, "More"))
		{
			return;
		}

		Plugin.Instance.Services.AdjustUi.Expand();
	}
}
