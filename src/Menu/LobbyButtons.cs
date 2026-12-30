using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>Who can join a multiplayer hunt, as buttons at the bottom of its gamemode's card.</summary>
public static class LobbyButtons
{
	/// <summary>The heading and the line under the buttons, in rows.</summary>
	private const float _headingRows = 0.9f;

	private const float _noteRows = 0.9f;

	private const int _columns = 3;

	public static float Height(ImGui gui)
	{
		return gui.GetRowHeight() * (_headingRows + _noteRows) + UiMetrics.ButtonHeight(gui) + UiMetrics.Gap(gui);
	}

	/// <summary>Draws the buttons into <paramref name="area" /> and puts the one pressed into the rules.</summary>
	public static void Draw(ImGui gui, ImRect area, RunSettings rules)
	{
		UiColumn rows = new(area, gui.GetRowHeight());

		UiWidgets.Heading(gui, rows.Row(_headingRows), "LOBBY");

		ImRect row = rows.Row(UiMetrics.ButtonHeight(gui) / gui.GetRowHeight());

		DrawKind(gui, UiWidgets.Column(gui, row, 0, _columns), rules, LobbyKind.Public);
		DrawKind(gui, UiWidgets.Column(gui, row, 1, _columns), rules, LobbyKind.Private);
		UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 2, _columns), UiIcon.Layers, "Multi",
			Color.Style.Action.Restart, false);

		string note = Note(rules.Lobby);
		ImRect line = rows.Row(_noteRows);

		UiText.Draw(gui, note, Color.Style.Text.Muted, line, UiText.Fit(gui, note, gui.Style.Layout.TextSize * 0.85f, line.W),
			0f);
	}

	private static string Note(LobbyKind kind)
	{
		return kind switch
		{
			LobbyKind.Private => "Joined by room ID before the start. Multi comes later.",
			_ => "Everyone can join at any time. Multi comes later."
		};
	}

	/// <summary>One kind, checked and in the page's accent while it is the chosen one.</summary>
	private static void DrawKind(ImGui gui, ImRect rect, RunSettings rules, LobbyKind kind)
	{
		bool chosen = rules.Lobby == kind;
		Color32 accent = chosen ? Color.Style.Action.Skip : Color.Style.Action.Restart;

		if (!UiWidgets.IconButton(gui, rect, chosen ? UiIcon.Check : UiIcon.People, kind.ToString(), accent))
		{
			return;
		}

		rules.Lobby = kind;
	}
}
