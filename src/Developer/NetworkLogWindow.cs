using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Link;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     The Network Log, for Devmode, to move and to size by its corner: every direct connection with its ping, the last
///     minute's traffic and ping as graphs, and under them each message that went out or came in. A click on one shows all of
///     it.
/// </summary>
public class NetworkLogWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Network Log";

	/// <summary>How big the window is the first time it opens, in rows.</summary>
	private const float _widthRows = 30f;

	private const float _heightRows = 26f;

	private const float _graphRows = 3.6f;

	/// <summary>How many messages are listed, newest first, and how much of a picked one is shown.</summary>
	private const int _mostRows = 80;

	private const int _mostLetters = 1500;

	private const int _titleLetters = 90;

	/// <summary>The least the graphs' scales go up to, so a quiet line is not drawn as a mountain.</summary>
	private const float _leastBytes = 1024f;

	private const float _leastPing = 100f;

	private const float _textSize = 0.8f;

	/// <summary>A message's time, its arrow, who, what for, how big and what it says.</summary>
	private static readonly float[] _columns = [0.14f, 0.05f, 0.17f, 0.09f, 0.1f, 0.45f];

	/// <summary>A line's player, what it is for, ping, quality, bytes in and bytes out.</summary>
	private static readonly float[] _lineColumns = [0.28f, 0.12f, 0.15f, 0.15f, 0.15f, 0.15f];

	private bool _mouseOver;

	private LinkPacket _picked;

	/// <summary>Whether the server messages are left out.</summary>
	private bool _steamOnly;

	private static Color32 InColor => Color.Style.Status.Positive;

	private static Color32 OutColor => Color.Style.Status.Info;

	public void OnZeepGUI(ImGui gui)
	{
		if (!Developer.On)
		{
			return;
		}

		try
		{
			LinkTraffic.Sample();
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"NetworkLogWindow: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Developer.ShowNetworkLog = false;
		}
	}

	private static string Arrow(LinkPacket packet)
	{
		return packet.IsOut ? ">" : "<";
	}

	private static Color32 ColorOf(LinkPacket packet)
	{
		return packet.IsOut ? OutColor : InColor;
	}

	/// <summary>A line over a filled area, each second a step wide, as the Task Manager draws it.</summary>
	private static void DrawCurve(ImGui gui, ImRect rect, Color32 color, List<float> shares)
	{
		float step = rect.W / LinkTraffic.HistorySeconds;
		float start = rect.Right - step * shares.Count;
		float height = rect.H - gui.GetRowHeight();
		Color32 fill = new(color.r, color.g, color.b, 50);

		for (int i = 0; i < shares.Count; i++)
		{
			float x = start + step * i;
			float before = i == 0 ? shares[i] : shares[i - 1];

			gui.Canvas.Rect(new ImRect(x, rect.Y, step, height * shares[i]), fill);
			gui.Canvas.Line(
				new Vector2(x, rect.Y + height * before),
				new Vector2(x + step, rect.Y + height * shares[i]),
				color,
				2f
			);
		}
	}

	private static void DrawGraph(ImGui gui, ImRect rect, string label, Color32 color, string scale, List<float> shares)
	{
		gui.Canvas.Rect(rect, Color.Style.Surface.Tile);

		for (int quarter = 1; quarter < 4; quarter++)
		{
			gui.Canvas.Rect(new ImRect(rect.X, rect.Y + rect.H * quarter * 0.25f, rect.W, 1f), Color.Style.Surface.Track);
		}

		DrawCurve(gui, rect, color, shares);
		UiText.Draw(gui, label, color, Top(gui, rect), Text(gui), 0f);
		UiText.Right(gui, scale, Color.Style.Text.Muted, Top(gui, rect), Text(gui));
	}

	/// <summary>The last minute, the newest second at the right: what came in and went out, and the slowest line's ping.</summary>
	private static void DrawGraphs(ImGui gui)
	{
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), gui.GetRowHeight() * _graphRows);
		IReadOnlyList<LinkSecond> seconds = LinkTraffic.Seconds;
		LinkSecond last = seconds.Count == 0 ? new LinkSecond() : seconds[seconds.Count - 1];
		float bytes = Mathf.Max(
			_leastBytes,
			seconds.Select(second => Mathf.Max(second.BytesIn, second.BytesOut)).DefaultIfEmpty(0).Max()
		);
		float ping = Mathf.Max(_leastPing, seconds.Select(second => second.Ping).DefaultIfEmpty(0).Max());
		ImRect traffic = UiWidgets.Column(gui, row, 0, 2);
		ImRect pings = UiWidgets.Column(gui, row, 1, 2);

		DrawGraph(
			gui,
			traffic,
			$"In {Size(last.BytesIn)}/s",
			InColor,
			$"up to {Size((long)bytes)}/s",
			seconds.Select(second => second.BytesIn / bytes).ToList()
		);
		DrawCurve(gui, traffic, OutColor, seconds.Select(second => second.BytesOut / bytes).ToList());
		UiText.Centre(gui, $"Out {Size(last.BytesOut)}/s", OutColor, Top(gui, traffic), Text(gui));
		DrawGraph(
			gui,
			pings,
			$"Ping {last.Ping} ms",
			Color.Style.Status.Close,
			$"up to {Mathf.RoundToInt(ping)} ms",
			seconds.Select(second => second.Ping / ping).ToList()
		);
	}

	private static void DrawLines(ImGui gui)
	{
		if (LinkTraffic.Lines.Count == 0)
		{
			UiText.Paragraph(
				gui,
				"No direct connection right now. There is one in a multiplayer hunt or a duel with someone " + "who has ATH.",
				Color.Style.Text.Muted
			);
			return;
		}

		DrawRow(
			gui,
			UiMetrics.Row(gui, 0.9f),
			_lineColumns,
			Color.Style.Text.Muted,
			["PLAYER", "FOR", "PING", "ARRIVES", "IN", "OUT"]
		);

		foreach (LinkLine line in LinkTraffic.Lines)
		{
			string quality = line.Quality < 0f ? "-" : $"{Mathf.RoundToInt(line.Quality * 100f)}%";

			DrawRow(
				gui,
				UiMetrics.Row(gui, 1f),
				_lineColumns,
				Color.Style.Text.Default,
				[line.Who, line.Channel, $"{line.Ping} ms", quality, Size(line.BytesIn), Size(line.BytesOut)]
			);
		}
	}

	private static void DrawRow(ImGui gui, ImRect row, float[] columns, Color32 color, string[] cells)
	{
		float gap = gui.Style.Layout.InnerSpacing;

		for (int column = 0; column < cells.Length; column++)
		{
			ImRect cell = UiWidgets.Cell(row, columns, column);

			UiText.Draw(gui, cells[column], color, new ImRect(cell.X, cell.Y, cell.W - gap, cell.H), Text(gui), 0f);
		}
	}

	/// <summary>Where the window opens, at the left edge. Imui keeps it where it is moved and sized after.</summary>
	private static ImRect FirstRect(ImGui gui)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = gui.GetRowHeight() * _widthRows;
		float height = Mathf.Min(gui.GetRowHeight() * _heightRows, screen.H);

		return new ImRect(screen.X + UiMetrics.Margin(gui), screen.Center.y - height * 0.5f, width, height);
	}

	private static string Readable(string text)
	{
		return RichText.Plain(text).Replace('\n', ' ');
	}

	private static string Size(long bytes)
	{
		return bytes < 1024 ? $"{bytes} B" : (bytes / 1024d).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
	}

	private static float Text(ImGui gui)
	{
		return gui.Style.Layout.TextSize * _textSize;
	}

	private static string Time(LinkPacket packet)
	{
		return packet.At.ToString("HH:mm:ss.f", CultureInfo.InvariantCulture);
	}

	/// <summary>A duel's message by its kind, any other by how it starts.</summary>
	private static string TitleOf(LinkPacket packet)
	{
		if (packet.Text.StartsWith("{", StringComparison.Ordinal))
		{
			return DuelMessage.Read(packet.Text)?.Kind.ToString() ?? "unreadable";
		}

		string plain = Readable(packet.Text);

		return plain.Length <= _titleLetters ? plain : plain.Substring(0, _titleLetters);
	}

	private static ImRect Top(ImGui gui, ImRect rect)
	{
		float pad = gui.Style.Layout.InnerSpacing;
		float height = gui.GetRowHeight();

		return new ImRect(rect.X + pad, rect.Top - height, rect.W - pad * 2f, height);
	}

	private static string Written(LinkPacket packet)
	{
		return
			$"{Time(packet)} UTC  {(packet.IsOut ? "OUT" : "IN ")}  {packet.Who}  {packet.Channel}  {packet.Bytes} B  {packet.Text}";
	}

	private void Draw(ImGui gui)
	{
		if (!Developer.ShowNetworkLog)
		{
			return;
		}

		UiTheme.Read(gui);

		ImStyleWindow previous = UiWindow.Translucent(gui);
		bool open = true;
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOver, FirstRect(gui));

		gui.Style.Window = previous;
		Developer.ShowNetworkLog = open;

		if (!began)
		{
			return;
		}

		try
		{
			DrawContent(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	private void DrawButtons(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.IconButton(
			    gui,
			    UiWidgets.Column(gui, row, 0, 4),
			    LinkTraffic.Paused ? UiIcon.Play : UiIcon.Pause,
			    LinkTraffic.Paused ? "Go On" : "Pause",
			    Color.Style.Action.Pause
		    ))
		{
			LinkTraffic.Paused = !LinkTraffic.Paused;
		}

		if (UiWidgets.IconButton(
			    gui,
			    UiWidgets.Column(gui, row, 1, 4),
			    UiIcon.People,
			    _steamOnly ? "All" : "Steam Only",
			    Color.Style.Action.Skip
		    ))
		{
			_steamOnly = !_steamOnly;
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 2, 4), UiIcon.Copy, "Copy Log", Color.Style.Action.Resume))
		{
			GUIUtility.systemCopyBuffer = string.Join("\n", LinkTraffic.Packets.Select(Written));
		}

		if (!UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 3, 4), UiIcon.Cross, "Clear", Color.Style.Action.Stop))
		{
			return;
		}

		LinkTraffic.Clear();
		_picked = null;
	}

	private void DrawContent(ImGui gui)
	{
		DrawLines(gui);
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawGraphs(gui);
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawButtons(gui);
		DrawPicked(gui);
		gui.AddSpacing(UiMetrics.Gap(gui));
		DrawLog(gui);
	}

	private void DrawLog(ImGui gui)
	{
		IEnumerable<LinkPacket> shown = LinkTraffic.Packets.Reverse()
			.Where(packet => !_steamOnly || packet.Channel != LinkTraffic.ServerChannel)
			.Take(_mostRows);

		foreach (LinkPacket packet in shown.ToList())
		{
			DrawPacket(gui, packet);
		}
	}

	private void DrawPacket(ImGui gui, LinkPacket packet)
	{
		ImRect row = UiMetrics.Row(gui, 1f);

		if (UiWidgets.Clickable(gui, row))
		{
			_picked = _picked == packet ? null : packet;
		}

		packet.Title ??= TitleOf(packet);
		DrawRow(
			gui,
			row,
			_columns,
			ColorOf(packet),
			[Time(packet), Arrow(packet), packet.Who, packet.Channel, Size(packet.Bytes), packet.Title]
		);
	}

	/// <summary>The whole text of the message clicked last. Another click on it puts it away.</summary>
	private void DrawPicked(ImGui gui)
	{
		if (_picked == null)
		{
			return;
		}

		string text = _picked.Text.Length <= _mostLetters ? _picked.Text : _picked.Text.Substring(0, _mostLetters) + " ...";

		UiText.Paragraph(gui, $"{Arrow(_picked)} {_picked.Who}, {Size(_picked.Bytes)}", ColorOf(_picked));
		UiText.Paragraph(gui, Readable(text), Color.Style.Text.Default);
	}
}
