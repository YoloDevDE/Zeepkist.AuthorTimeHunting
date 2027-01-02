using System;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Hud;

/// <summary>
///     The root of what stays on the screen while driving. An element says how big it is and draws what is in it; its window,
///     Scale, Font, Opacity, Compact and frames come from here, so what is added here is there for every element.
/// </summary>
public abstract class HudElement
{
	/// <summary>How big the elements are, as a share of the theme: a little smaller than the menus.</summary>
	private const float _baseScale = 0.92f;

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How long an element takes to tuck away what Compact leaves out, or to bring it back, in seconds.</summary>
	private const float _compactSeconds = 0.25f;

	/// <summary>The room between two elements in the same place, in rows.</summary>
	private const float _spacingRows = 0.3f;

	/// <summary>The room inside an element around what it holds, as a multiple of the room between things in a row.</summary>
	private const float _padShare = 2.5f;

	private readonly HudTarget _target;

	private readonly string _title;

	/// <summary>How far it is toward Compact: 0 all out, 1 tucked away.</summary>
	private float _compact;

	private bool _mouseOver;

	protected HudElement(string title, HudTarget target)
	{
		_title = title;
		_target = target;
	}

	/// <summary>Whether drawing it went wrong. It stays away until the next hunt starts, and the others go on.</summary>
	public bool Failed { get; private set; }

	/// <summary>Its place, size and opacity as the player set them.</summary>
	public abstract HudWindow Window { get; }

	/// <summary>When it is Compact: always, never, or on Auto while an attempt is being driven.</summary>
	protected abstract LevelCardLayout Layout { get; }

	/// <summary>How far it is toward Compact this frame, eased: 0 all out, 1 tucked away.</summary>
	protected float Compact => UiMotion.Ease(_compact);

	/// <summary>The room between two elements in the same place.</summary>
	public static float Spacing(ImGui gui)
	{
		return gui.GetRowHeight() * _spacingRows;
	}

	/// <summary>A hunt starts: an element that failed gets another try.</summary>
	public void Retry()
	{
		Failed = false;
	}

	/// <summary>Whether it is on the screen this frame. Without a hunt on the HUD <paramref name="view" /> is null.</summary>
	public abstract bool Shows(RunHudView view);

	/// <summary>Called in every frame it is not on the screen.</summary>
	public virtual void Rest()
	{
	}

	/// <summary>Moves on toward what its layout asks for, or back.</summary>
	public void Follow(bool driving)
	{
		bool wanted = Layout == LevelCardLayout.Compact || (Layout == LevelCardLayout.Auto && driving);

		_compact = Mathf.MoveTowards(_compact, wanted ? 1f : 0f, Time.unscaledDeltaTime / _compactSeconds);
	}

	/// <summary>How big it is in its own Scale and Font. Nothing once it failed.</summary>
	public Vector2 Measure(ImGui gui, AthCtx ctx)
	{
		ImStyleSheet previous = Enter(gui);

		try
		{
			return Size(gui, ctx);
		}
		catch (Exception e)
		{
			Fail(e);

			return Vector2.zero;
		}
		finally
		{
			gui.Style = previous;
		}
	}

	/// <summary>Where it stands while it hangs on another element, or null while its settings place it.</summary>
	public virtual ImRect? Dock(ImGui gui, Vector2 size)
	{
		return null;
	}

	public void Draw(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		if (Failed)
		{
			return;
		}

		ImStyleSheet previous = Enter(gui);

		try
		{
			DrawWindow(gui, rect, view, ctx);
		}
		catch (Exception e)
		{
			Fail(e);
		}
		finally
		{
			gui.Style = previous;
		}
	}

	protected abstract Vector2 Size(ImGui gui, AthCtx ctx);

	protected abstract void DrawContent(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx);

	protected static float Pad(ImGui gui)
	{
		return gui.Style.Layout.InnerSpacing * _padShare;
	}

	/// <summary>A width as a share of the screen, kept between two in pixels, grown and shrunk with Scale and Width.</summary>
	protected static float ScreenShare(ImGui gui, HudWindow window, float share, float min, float max)
	{
		float scale = _baseScale * UiScale.Factor(window.Scale.Value) * UiScale.Factor(window.Width.Value);

		return UiMetrics.Width(gui, share * scale, min * scale, max * scale);
	}

	private void Fail(Exception e)
	{
		Logger.LogError($"{_title}: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
		Failed = true;
	}

	/// <summary>
	///     ATH's theme a little smaller, then as big as Scale and Font say, the rows as tall as Height does. Hands back the
	///     style it replaced.
	/// </summary>
	private ImStyleSheet Enter(ImGui gui)
	{
		ImStyleSheet previous = gui.Style;

		UiScale.Push(gui, _baseScale * UiScale.Factor(Window.Scale.Value), UiScale.Factor(Window.Font.Value));
		UiScale.Stretch(gui, UiScale.Factor(Window.Height.Value));

		return previous;
	}

	/// <summary>
	///     A window without its own back and padding: the island is its look, painted in the color the window would have, as
	///     solid as Opacity says.
	/// </summary>
	private void DrawWindow(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		float opacity = Window.Opacity.Value / 100f;
		Color32 back = UiWindow.Back(gui, opacity);
		ImStyleWindow style = UiWindow.Translucent(gui, opacity);

		RunBarBand.Bare(gui);

		bool open = true;
		bool began = gui.BeginWindow(_title, ref open, ref _mouseOver, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawIsland(gui, rect, back, view);
			DrawContent(gui, rect, view, ctx);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The back, round at every corner, with the Warning Frame and the HUD Editor's frame around it.</summary>
	private void DrawIsland(ImGui gui, ImRect rect, Color32 back, RunHudView view)
	{
		float radius = RunBarBand.Radius(gui);

		gui.Canvas.Rect(rect, back, radius);

		if (view != null)
		{
			UiWarningFrame.Draw(gui, rect, radius, view);
		}

		QuickEditFrame.Draw(gui, rect, radius, _target);
	}
}
