using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     Where the Hunt Bar's windows go on the screen, and which places each layout can take: a bar along the top or
///     bottom, a column down a side, an L only in a corner.
/// </summary>
public static class RunBarPlacement
{
	public static bool Allows(HudLayout layout, HudVertical vertical, HudHorizontal horizontal)
	{
		return Row(layout, vertical) == vertical && Column(layout, horizontal) == horizontal;
	}

	/// <summary>The column the layout puts the bar in. Only a bar can sit in the center; the others go to the right.</summary>
	public static HudHorizontal Column(HudLayout layout, HudHorizontal horizontal)
	{
		if (layout == HudLayout.Horizontal || horizontal != HudHorizontal.Center)
		{
			return horizontal;
		}

		return HudHorizontal.Right;
	}

	/// <summary>
	///     A window against the edges the place picks. At the top it hangs from its top edge, at the bottom it stands
	///     on its bottom edge, in the middle it hangs from where <paramref name="fixedHeight" /> would be centered - so
	///     what slides out of it never moves the part that is always there. The offsets in the settings move it from there.
	/// </summary>
	public static ImRect Place(
		ImGui gui,
		HudVertical vertical,
		HudHorizontal horizontal,
		float width,
		float height,
		float fixedHeight
	)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		ImRect screen = gui.Canvas.SafeScreenRect;
		float margin = UiMetrics.Margin(gui);

		float x = horizontal switch
		{
			HudHorizontal.Left => screen.Left + margin,
			HudHorizontal.Right => screen.Right - width - margin,
			_ => screen.X + (screen.W - width) * 0.5f,
		};

		float y = vertical switch
		{
			HudVertical.Bottom => screen.Bottom + margin * 0.5f,
			HudVertical.Middle => screen.Y + (screen.H + fixedHeight) * 0.5f - height,
			_ => screen.Top - margin * 0.5f - height,
		};

		return new ImRect(x + config.RunBarOffsetX.Value, y - config.RunBarOffsetY.Value, width, height);
	}

	/// <summary>The row the layout puts the bar in. Only a column can stand in the middle; the others go to the top.</summary>
	public static HudVertical Row(HudLayout layout, HudVertical vertical)
	{
		if (layout == HudLayout.Vertical || vertical != HudVertical.Middle)
		{
			return vertical;
		}

		return HudVertical.Top;
	}

	/// <summary>
	///     The corner's side arm: flush with the corner end of the arm along the edge, under it in a top corner and
	///     over it in a bottom one, growing away from it.
	/// </summary>
	public static ImRect SideArm(
		ImRect edgeArm,
		HudVertical vertical,
		HudHorizontal horizontal,
		float width,
		float height,
		float gap
	)
	{
		float x = horizontal == HudHorizontal.Left ? edgeArm.X : edgeArm.Right - width;

		if (vertical == HudVertical.Bottom)
		{
			return new ImRect(x, edgeArm.Top + gap, width, height);
		}

		return new ImRect(x, edgeArm.Y - gap - height, width, height);
	}
}
