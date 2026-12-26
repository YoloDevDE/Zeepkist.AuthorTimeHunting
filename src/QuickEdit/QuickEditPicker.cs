using System.Collections.Generic;
using System.Linq;
using Imui.Core;
using Imui.IO.Events;
using UnityEngine;
using ZeepSDK.UI;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     Picks the HUD window Quick Edit sets up next: while it is choosing, the window under the pointer is framed
///     white, and a click on it picks it. Drawn before every HUD window, so the click never reaches a button on it.
/// </summary>
public class QuickEditPicker : IZeepGUIDrawer
{
	/// <summary>Where each HUD window was drawn this frame, and where last frame, which the pointer is tested against.</summary>
	private Dictionary<HudTarget, ImRect> _offered = new();

	private Dictionary<HudTarget, ImRect> _shown = new();

	/// <summary>The HUD window under the pointer while choosing, or null.</summary>
	public HudTarget? Hovered { get; private set; }

	public void OnZeepGUI(ImGui gui)
	{
		(_shown, _offered) = (_offered, _shown);
		_offered.Clear();
		Hovered = null;

		QuickEditWindow window = Plugin.Instance.Services.QuickEdit;

		if (!window.Choosing)
		{
			return;
		}

		Hovered = Under(gui.Input.MousePosition);

		ImMouseEvent click = gui.Input.MouseEvent;

		if (Hovered == null || click.Type != ImMouseEventType.Down || !click.LeftButton)
		{
			return;
		}

		gui.Input.UseMouseEvent();
		window.Pick(Hovered.Value);
	}

	/// <summary>Notes where a HUD window is drawn this frame; one in two parts, like the Run Bar's corner, takes both.</summary>
	public void Offer(HudTarget target, ImRect rect)
	{
		if (!_offered.TryGetValue(target, out ImRect known))
		{
			_offered[target] = rect;
			return;
		}

		float left = Mathf.Min(known.X, rect.X);
		float bottom = Mathf.Min(known.Y, rect.Y);

		_offered[target] = new ImRect(left, bottom, Mathf.Max(known.Right, rect.Right) - left,
			Mathf.Max(known.Top, rect.Top) - bottom);
	}

	private HudTarget? Under(Vector2 pointer)
	{
		return _shown.Where(shown => shown.Value.Contains(pointer)).Select(shown => (HudTarget?)shown.Key)
			.FirstOrDefault();
	}
}
