using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     A panel of ATH's own beside the game's pause menu, in the same look, so the game's buttons stay where they are.
///     <see cref="PauseMenuLinks" /> takes the controller from one to the other.
/// </summary>
public class PauseMenuPanel
{
	/// <summary>Where a panel starts left and right of the menu, in widths of it: a little apart from it.</summary>
	public const float Left = -1.04f;

	public const float Right = 1.04f;

	private const string _name = "ATH Panel";

	/// <summary>The game's name for the menu's headline.</summary>
	private const string _gameTitle = "Title";

	/// <summary>Where the game's own buttons are in the menu, as shares of it. ATH's rows line up with them.</summary>
	private const float _rowsLeft = 0.1f;

	private const float _rowsRight = 0.9f;

	private const float _rowsTop = 0.75f;

	/// <summary>How tall a row is: as tall as the game's with all seven of its buttons.</summary>
	private const float _rowHeight = 0.1f;

	/// <summary>What stays empty under the last row.</summary>
	private const float _bottom = 0.05f;

	/// <summary>What stays empty at the sides of the room under the rows.</summary>
	private const float _roomSide = 0.05f;

	private readonly RectTransform _back;

	private readonly PauseMenuUI _menu;

	/// <summary>As big as the menu and beside it, so a share of the one is a share of the other.</summary>
	private readonly RectTransform _root;

	private readonly RectTransform _rows;

	/// <summary>Whether the panel is as tall as the menu, with <see cref="Room" /> under its rows.</summary>
	private readonly bool _tall;

	/// <summary><paramref name="side" /> is <see cref="Left" /> or <see cref="Right" />.</summary>
	public PauseMenuPanel(PauseMenuUI menu, string title, float side, bool tall)
	{
		_tall = tall;
		_menu = menu;
		_root = Child(_name, menu.transform);
		_root.SetAsFirstSibling();
		_root.anchorMin = new Vector2(side, 0f);
		_root.anchorMax = new Vector2(side + 1f, 1f);
		_back = Back(menu);
		AddTitle(title);
		_rows = Child("Rows", _root);
		Arrange(_rows.gameObject.AddComponent<VerticalLayoutGroup>());
		Room = Child("Room", _root);
	}

	/// <summary>What is free under the rows of a tall panel.</summary>
	public RectTransform Room { get; }

	public bool Shown => _root != null && _root.gameObject.activeSelf;

	/// <summary>Where the rows of buttons go, the first one on top.</summary>
	public Transform Rows => _rows;

	/// <summary>Makes the panel as tall as this many rows need.</summary>
	public void Fit(int rows)
	{
		float end = _rowsTop - rows * _rowHeight;

		_rows.anchorMin = new Vector2(_rowsLeft, end);
		_rows.anchorMax = new Vector2(_rowsRight, _rowsTop);
		_back.anchorMin = new Vector2(0f, _tall ? 0f : end - _bottom);
		Room.anchorMin = new Vector2(_roomSide, _bottom);
		Room.anchorMax = new Vector2(1f - _roomSide, end - _bottom * 0.5f);
	}

	/// <summary>Shows the panel with this many rows on it right now. Without a row it is gone.</summary>
	public void Show(int rows)
	{
		_root.gameObject.SetActive(rows > 0);
		Fit(rows);
	}

	public bool Holds(GenericButton button)
	{
		return button != null && button.transform.IsChildOf(_root);
	}

	public void Destroy()
	{
		if (_root == null)
		{
			return;
		}

		Object.Destroy(_root.gameObject);
	}

	/// <summary>The menu's own back once more.</summary>
	private RectTransform Back(PauseMenuUI menu)
	{
		RectTransform back = Child("Back", _root);
		Image theirs = menu.GetComponent<Image>();
		Image mine = back.gameObject.AddComponent<Image>();

		mine.sprite = theirs.sprite;
		mine.type = theirs.type;
		mine.material = theirs.material;
		mine.color = theirs.color;
		mine.pixelsPerUnitMultiplier = theirs.pixelsPerUnitMultiplier;

		return back;
	}

	/// <summary>A copy of the menu's headline, at the same height.</summary>
	private void AddTitle(string text)
	{
		Transform theirs = _menu.transform.Find(_gameTitle);

		if (theirs == null)
		{
			return;
		}

		GameObject title = Object.Instantiate(theirs.gameObject, _root);

		GameButtons.Write(title.GetComponent<TMP_Text>(), text);
	}

	/// <summary>All of its parent, until its anchors say otherwise.</summary>
	private static RectTransform Child(string name, Transform parent)
	{
		GameObject child = new(name, typeof(RectTransform));
		RectTransform rect = child.GetComponent<RectTransform>();

		rect.SetParent(parent, false);
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;

		return rect;
	}

	private static void Arrange(VerticalLayoutGroup layout)
	{
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = true;
	}
}
