using System;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using BepInEx.Configuration;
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

	/// <summary>How far it is faded out while driving: 0 all there, 1 gone.</summary>
	private float _hidden;

	protected HudElement(string title, HudTarget target)
	{
		_title = title;
		_target = target;
	}

	/// <summary>Whether drawing it went wrong. It stays away until the next hunt starts, and the others go on.</summary>
	public bool Failed { get; private set; }

	/// <summary>Whether it is all gone while driving. It keeps its room, so the others stay where they are.</summary>
	public bool Hidden => _hidden >= 1f;

	/// <summary>The fade it comes in with when it does not come with the others, or null.</summary>
	public virtual UiFadeIn OwnFade => null;

	/// <summary>Whether the others in its place make room for it although it places itself with <see cref="Dock" />.</summary>
	public virtual bool KeepsRoom => false;

	/// <summary>Its place, size and opacity as the player set them.</summary>
	public abstract HudWindow Window { get; }

	/// <summary>How big it is at 100 %, as a share of the theme.</summary>
	protected virtual float BaseScale => _baseScale;

	/// <summary>Whether the pointer is on it.</summary>
	protected bool MouseOver { get; private set; }

	protected float Opacity => Window.Opacity.Value / 100f;

	/// <summary>How far it is toward Compact this frame, eased: 0 all out, 1 tucked away.</summary>
	protected float Compact => UiMotion.Ease(_compact);

	/// <summary>The room between two elements in the same place.</summary>
	public static float Spacing(ImGui gui)
	{
		return gui.GetRowHeight() * _spacingRows;
	}

	/// <summary>Where it stands while it hangs on another element, or null while its settings place it.</summary>
	public virtual ImRect? Dock(ImGui gui, Vector2 size)
	{
		return null;
	}

	public void Draw(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		if (Failed || Hidden)
		{
			return;
		}

		int firstVertex = gui.MeshBuffer.VerticesCount;
		ImStyleSheet previous = Enter(gui);

		try
		{
			DrawOnScreen(gui, rect, view, ctx);
			UiFadeIn.Fade(gui, firstVertex, 1f - UiMotion.Ease(_hidden));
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

	/// <summary>Called in every frame, on the screen or not: it makes a little more room for the race, or comes back out.</summary>
	public virtual void Follow(RunHudView view, HudLook look)
	{
		DrivingMode mode = Mode(look);
		float step = Time.unscaledDeltaTime / _compactSeconds;

		_compact = Mathf.MoveTowards(_compact, mode == DrivingMode.Compact ? 1f : 0f, step);
		_hidden = Mathf.MoveTowards(_hidden, mode == DrivingMode.Hide ? 1f : 0f, step);
	}

	/// <summary>How big it is in its own Scale and Font. Nothing once it failed.</summary>
	public Vector2 Measure(ImGui gui, RunHudView view, AthCtx ctx)
	{
		ImStyleSheet previous = Enter(gui);

		try
		{
			return Size(gui, view, ctx);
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

	/// <summary>Called in every frame it is not on the screen.</summary>
	public virtual void Rest()
	{
	}

	/// <summary>Whether it is on the screen this frame. Without a hunt on the HUD <paramref name="view" /> is null.</summary>
	public abstract bool Shows(RunHudView view);

	/// <summary>A hunt starts: an element that failed gets another try, and one with its own fade comes in with it.</summary>
	public void Start()
	{
		Failed = false;

		if (OwnFade == null)
		{
			return;
		}

		OwnFade.Restart();
	}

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

	/// <summary>The back, round at every corner, with the Warning Frame and the HUD Editor's frame around it.</summary>
	protected virtual void DrawBack(ImGui gui, ImRect rect, RunHudView view)
	{
		float radius = RunBarBand.Radius(gui);

		gui.Canvas.Rect(rect, UiWindow.Back(gui, Opacity), radius);

		if (view != null)
		{
			UiWarningFrame.Draw(gui, rect, radius, view);
		}

		QuickEditFrame.Draw(gui, rect, radius, _target);
	}

	protected abstract void DrawContent(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx);

	/// <summary>Under every window, so the HUD never covers a menu or takes its clicks.</summary>
	protected virtual void DrawOnScreen(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		UiPointer.DrawSurface(
			gui,
			_title,
			rect,
			() =>
			{
				MouseOver = UiPointer.IsOn(gui, rect);
				DrawBack(gui, rect, view);
				DrawContent(gui, rect, view, ctx);
			}
		);
	}

	/// <summary>What it does in that look. One without the setting is never there while driving.</summary>
	protected virtual DrivingMode Mode(HudLook look)
	{
		if (Window.WhileDriving == null)
		{
			return DrivingMode.DoNothing;
		}

		return look switch
		{
			HudLook.Driving => Window.WhileDriving.Value,
			HudLook.Compact => DrivingMode.Compact,
			_ => DrivingMode.DoNothing,
		};
	}

	protected abstract Vector2 Size(ImGui gui, RunHudView view, AthCtx ctx);

	/// <summary>A size setting as a factor, 1 for an element without it.</summary>
	private static float Factor(ConfigEntry<int> percent)
	{
		return percent == null ? 1f : UiScale.Factor(percent.Value);
	}

	/// <summary>
	///     ATH's theme a little smaller, then as big as Scale and Font say, the rows as tall as Height does. Hands back the
	///     style it replaced.
	/// </summary>
	private ImStyleSheet Enter(ImGui gui)
	{
		ImStyleSheet previous = gui.Style;

		UiScale.Push(gui, BaseScale * UiScale.Factor(Window.Scale.Value), Factor(Window.Font));
		UiScale.Stretch(gui, Factor(Window.Height));

		return previous;
	}

	private void Fail(Exception e)
	{
		Logger.LogError($"{_title}: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
		Failed = true;
	}
}
