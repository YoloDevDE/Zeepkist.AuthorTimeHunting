using System.Linq;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     The eight places at the screen's edge a dragged HUD window can be dropped on: the corners and the middle of each
///     edge. They show while it is dragged, and the one it is close to lights up. Dropped there it takes the place,
///     anywhere else it stays where it is.
/// </summary>
public class HudMagnets
{
	/// <summary>How close the window's own corner or edge has to be to the screen's, in rows.</summary>
	private const float _reachRows = 2.5f;

	/// <summary>How long and how thick a place's mark is, in rows.</summary>
	private const float _longRows = 5f;

	private const float _thickRows = 0.8f;

	private const byte _idleAlpha = 70;

	private const byte _nearAlpha = 230;

	private static readonly (HudVertical Vertical, HudHorizontal Horizontal)[] _places =
	[
		(HudVertical.Top, HudHorizontal.Left), (HudVertical.Top, HudHorizontal.Center), (HudVertical.Top, HudHorizontal.Right),
		(HudVertical.Middle, HudHorizontal.Left), (HudVertical.Middle, HudHorizontal.Right),
		(HudVertical.Bottom, HudHorizontal.Left), (HudVertical.Bottom, HudHorizontal.Center),
		(HudVertical.Bottom, HudHorizontal.Right)
	];

	/// <summary>The place the dragged window is close to, or null.</summary>
	private (HudVertical Vertical, HudHorizontal Horizontal)? _near;

	/// <summary>Shows the places while a window drawn at <paramref name="dragged" /> is held, and finds the one it is close to.</summary>
	public void Follow(ImGui gui, ImRect dragged)
	{
		float reach = gui.GetRowHeight() * _reachRows;
		ImRect screen = Edge(gui);
		(HudVertical Vertical, HudHorizontal Horizontal) nearest = _places.OrderBy(place => Distance(screen, dragged, place))
			.First();

		_near = Distance(screen, dragged, nearest) <= reach ? nearest : null;

		foreach ((HudVertical Vertical, HudHorizontal Horizontal) place in _places)
		{
			DrawMark(gui, screen, place, place == _near);
		}
	}

	/// <summary>The window was let go: close to a place it takes it, without an offset.</summary>
	public void Drop(HudWindow window)
	{
		if (_near == null)
		{
			return;
		}

		(HudVertical vertical, HudHorizontal horizontal) = _near.Value;

		window.Layout.Value = LayoutAt(window, vertical, horizontal);
		window.Vertical.Value = vertical;
		window.Horizontal.Value = horizontal;
		window.OffsetX.Value = 0;
		window.OffsetY.Value = 0;
		DockLevelCard(window, vertical, horizontal);
	}

	/// <summary>The Level Card dropped on the Hunt Bar hangs under it. Dropped anywhere else it is a card again.</summary>
	private static void DockLevelCard(HudWindow window, HudVertical vertical, HudHorizontal horizontal)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		if (window != config.LevelCardWindow)
		{
			return;
		}

		bool onBar = config.RunBarLayout.Value == HudLayout.Horizontal && config.RunBarVertical.Value == vertical
		                                                               && config.RunBarHorizontal.Value == horizontal;

		if (onBar)
		{
			config.LevelCardOrientation.Value = CardOrientation.UnderHuntBar;
			return;
		}

		if (config.LevelCardOrientation.Value != CardOrientation.UnderHuntBar)
		{
			return;
		}

		config.LevelCardOrientation.Value = CardOrientation.Auto;
	}

	public void Forget()
	{
		_near = null;
	}

	/// <summary>
	///     The layout for a place: a bar in the middle of the top and bottom edge, a column in the middle of a side. In a corner
	///     windows line up by the Corner layout, while the Hunt Bar keeps its own shape.
	/// </summary>
	public static HudLayout LayoutAt(HudWindow window, HudVertical vertical, HudHorizontal horizontal)
	{
		if (horizontal == HudHorizontal.Center)
		{
			return HudLayout.Horizontal;
		}

		if (vertical == HudVertical.Middle)
		{
			return HudLayout.Vertical;
		}

		return window.Priority == null ? window.Layout.Value : HudLayout.Corner;
	}

	/// <summary>Where the windows stand against: the screen without the margin they keep.</summary>
	private static ImRect Edge(ImGui gui)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float margin = UiMetrics.Margin(gui);

		return new ImRect(screen.X + margin, screen.Y + margin * 0.5f, screen.W - margin * 2f, screen.H - margin);
	}

	/// <summary>How far the window's corner or edge is from the screen's.</summary>
	private static float Distance(ImRect screen, ImRect dragged, (HudVertical Vertical, HudHorizontal Horizontal) place)
	{
		return Vector2.Distance(Anchor(screen, place), Anchor(dragged, place));
	}

	private static Vector2 Anchor(ImRect rect, (HudVertical Vertical, HudHorizontal Horizontal) place)
	{
		float x = place.Horizontal switch
		{
			HudHorizontal.Left => rect.X,
			HudHorizontal.Right => rect.Right,
			_ => rect.Center.x
		};
		float y = place.Vertical switch
		{
			HudVertical.Bottom => rect.Y,
			HudVertical.Top => rect.Top,
			_ => rect.Center.y
		};

		return new Vector2(x, y);
	}

	/// <summary>A lying bar, a standing one or a square in the corner, in ATH's purple while the window is close.</summary>
	private static void DrawMark(ImGui gui, ImRect screen, (HudVertical Vertical, HudHorizontal Horizontal) place, bool near)
	{
		float row = gui.GetRowHeight();
		float width = row * (place.Horizontal == HudHorizontal.Center ? _longRows : _thickRows);
		float height = row * (place.Vertical == HudVertical.Middle ? _longRows : _thickRows);
		Vector2 anchor = Anchor(screen, place);
		Vector2 inward = Anchor(new ImRect(0f, 0f, width, height), place);
		ImRect mark = new(anchor.x - inward.x, anchor.y - inward.y, width, height);
		Color32 colour = near ? Color.Zeepkist.Medal.Author : Color.Style.Surface.White;

		colour.a = near ? _nearAlpha : _idleAlpha;
		gui.Canvas.Rect(mark, colour, row * _thickRows * 0.3f);
	}
}
