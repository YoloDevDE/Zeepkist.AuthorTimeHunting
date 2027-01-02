using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     The controller's ways between the game's pause menu and the two <see cref="PauseMenuPanel" />s beside it. Left
///     and right always enter a panel on its first button that can be pressed, whichever button they come from. What the
///     game itself shows where the hunt's panel is moves out of its way: Subscribe and the counter of special blocks.
/// </summary>
public class PauseMenuLinks
{
	/// <summary>Where the game has Subscribe, as shares of the menu, and where it goes while the hunt's panel is there.</summary>
	private static readonly Rect _subscribeHome = new(1.05f, 0.36f, 0.55f, 0.1f);

	private static readonly Rect _subscribeUnderPanel = new(1.05f, -0.11f, 0.55f, 0.1f);

	/// <summary>
	///     The counter of random blocks, cheese and wrenches, and the back behind it, where the game has them. While the
	///     hunt's panel is there they move by <see cref="_underLeftPanel" />.
	/// </summary>
	private static readonly Rect _counterHome = new(1.05f, 0.5f, 1.05f, 0.45f);

	private static readonly Rect _counterBackHome = new(1f, 0.48f, 1.12f, 0.49f);

	private static readonly Vector2 _underLeftPanel = new(-2.16f, -0.6f);

	private readonly RectTransform _counter;

	private readonly RectTransform _counterBack;

	private readonly PauseMenuPanel _left;

	private readonly PauseMenuUI _menu;

	private readonly PauseMenuPanel _right;

	public PauseMenuLinks(PauseMenuUI menu, PauseMenuPanel left, PauseMenuPanel right)
	{
		_menu = menu;
		_left = left;
		_right = right;
		_counter = menu.transform.Find("Gifts Counter Holder") as RectTransform;
		_counterBack = menu.transform.Find("Gift Counter Background") as RectTransform;
	}

	private RectTransform Subscribe => (RectTransform)_menu.SubscribeHolder.transform;

	/// <summary>Links the menu to the rows on both panels right now. A panel without rows is not there.</summary>
	public void Link(List<List<GenericButton>> left, List<List<GenericButton>> right)
	{
		List<GenericButton> menu = MenuButtons();

		LinkMenu(menu, Entry(left), Entry(right));
		LinkRows(left);
		LinkRows(right);

		for (int i = 0; i < left.Count; i++)
		{
			left[i][left[i].Count - 1].right = At(menu, i);
		}

		for (int i = 0; i < right.Count; i++)
		{
			right[i][0].left = At(menu, i);
		}

		LinkSubscribe(right);
		PlaceCounter(right.Count > 0 ? _underLeftPanel : Vector2.zero);
	}

	/// <summary>Subscribe and the counter back where the game has them, when ATH is turned off.</summary>
	public void Restore()
	{
		if (_menu == null)
		{
			return;
		}

		Place(Subscribe, _subscribeHome);
		PlaceCounter(Vector2.zero);
	}

	/// <summary>The button at this place, or the last one of a shorter row.</summary>
	private static GenericButton At(List<GenericButton> buttons, int index)
	{
		return buttons[Mathf.Min(index, buttons.Count - 1)];
	}

	/// <summary>The first button of the panel that does something right now, or null without a panel.</summary>
	private static GenericButton Entry(List<List<GenericButton>> rows)
	{
		if (rows.Count == 0)
		{
			return null;
		}

		GenericButton clickable = rows.SelectMany(row => row).FirstOrDefault(button => !button.disabled);

		return clickable == null ? rows[0][0] : clickable;
	}

	private static void LinkRow(List<List<GenericButton>> rows, int index)
	{
		List<GenericButton> row = rows[index];

		for (int i = 0; i < row.Count; i++)
		{
			row[i].up = index > 0 ? At(rows[index - 1], i) : null;
			row[i].down = index < rows.Count - 1 ? At(rows[index + 1], i) : null;
			row[i].left = i > 0 ? row[i - 1] : null;
			row[i].right = i < row.Count - 1 ? row[i + 1] : null;
		}
	}

	/// <summary>Within the panel: side by side in a row, up and down to the button at the same place of the next one.</summary>
	private static void LinkRows(List<List<GenericButton>> rows)
	{
		for (int row = 0; row < rows.Count; row++)
		{
			LinkRow(rows, row);
		}
	}

	private static void Place(RectTransform part, Rect place)
	{
		if (part == null)
		{
			return;
		}

		part.anchorMin = place.min;
		part.anchorMax = place.max;
	}

	/// <summary>
	///     A way left the game uses itself stays the game's. Right is the hunt's while there is one, also where the game
	///     has Subscribe, which is under the hunt's buttons then.
	/// </summary>
	private void LinkMenu(List<GenericButton> menu, GenericButton left, GenericButton right)
	{
		foreach (GenericButton button in menu)
		{
			if (button.left == null || _left.Holds(button.left))
			{
				button.left = left;
			}

			if (right != null || _right.Holds(button.right))
			{
				button.right = right;
			}
		}
	}

	private void LinkSubscribe(List<List<GenericButton>> right)
	{
		if (right.Count == 0)
		{
			Place(Subscribe, _subscribeHome);
			return;
		}

		List<GenericButton> last = right[right.Count - 1];

		Place(Subscribe, _subscribeUnderPanel);
		_menu.SubscribeButton.up = last[0];

		foreach (GenericButton button in last)
		{
			button.down = _menu.SubscribeButton;
		}
	}

	/// <summary>The game's buttons on screen right now, top to bottom.</summary>
	private List<GenericButton> MenuButtons()
	{
		List<GenericButton> buttons =
		[
			_menu.ContinueButton, _menu.ResetButton, _menu.PhotoModeButton, _menu.HostControlButton, _menu.SettingsButton,
			_menu.QuitButton, _menu.MuteButton,
		];

		return buttons.Where(button => button.gameObject.activeInHierarchy).ToList();
	}

	private void PlaceCounter(Vector2 shift)
	{
		Place(_counter, new Rect(_counterHome.position + shift, _counterHome.size));
		Place(_counterBack, new Rect(_counterBackHome.position + shift, _counterBackHome.size));
	}
}
