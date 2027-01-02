using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Steamworks;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The strip at the bottom of the menu, as a console game shows who is playing: the Steam profile picture, the
///     player's name, their best Author Time Hunt and how many trophies they collected, how many runs this machine has recorded and
///     every medal they
///     took, and whether GTR, Steam and Zeepkist's server are up.
/// </summary>
public static class PlayerBar
{
	/// <summary>How tall the bar is, in rows.</summary>
	private const float _rows = 2.2f;

	private const string _authorGoal = "Author";

	/// <summary>The medals counted again only when a run was added, not every frame.</summary>
	private static MedalTally _tally;

	/// <summary>The bar in <paramref name="rect" />; <paramref name="health" /> adds the servers' state at its right end.</summary>
	public static void Draw(ImGui gui, ImRect rect, bool health)
	{
		float pad = UiMetrics.Gap(gui);
		float row = gui.GetRowHeight();
		ImRect inner = rect.WithPadding(pad * 0.5f);
		ImRect picture = inner.TakeLeft(inner.H, pad, out ImRect rest);
		float healthWidth = health ? Mathf.Min(rest.W * 0.25f, row * 8f) : 0f;
		ImRect servers = rest.TakeRight(healthWidth, health ? pad : 0f, out ImRect words);
		ImRect upper = new(words.X, words.Center.y, words.W, words.H * 0.5f);
		ImRect lower = new(words.X, words.Y, words.W, words.H * 0.5f);
		MedalTally tally = Tally();

		gui.Canvas.Rect(rect, Color.Style.Surface.Panel, pad * 0.6f);
		gui.Canvas.Rect(new ImRect(rect.X, rect.Top - 2f, rect.W, 2f), Color.Zeepkist.Medal.Author);
		DrawPicture(gui, picture);
		DrawName(gui, upper);
		DrawMedals(gui, lower, tally);

		if (!health)
		{
			return;
		}

		DrawHealth(gui, servers);
	}

	public static float Height(ImGui gui)
	{
		return gui.GetRowHeight() * _rows;
	}

	/// <summary>The player's name in the lobby, else on Steam.</summary>
	public static string PlayerName()
	{
		string name = ZeepkistNetwork.LocalPlayer?.Username;

		if (!string.IsNullOrEmpty(name))
		{
			return name;
		}

		return SteamClient.IsValid ? SteamClient.Name : "Player";
	}

	private static Color32 BackendColour(HealthStatus status)
	{
		if (!status.Checked)
		{
			return Color.Style.Text.Muted;
		}

		return status.IsUp ? Color.Style.Status.Good : Color.Style.Status.Danger;
	}

	/// <summary>The most author medals one finished Author Time Hunt took, or nothing before the first one.</summary>
	private static string Best()
	{
		List<RunRecord> authorHunts = Plugin.Instance.Services.History.Records.Where(record =>
				!record.Aborted && !record.Invalid && (record.Goal == null || record.Goal == _authorGoal)
			)
			.ToList();

		if (authorHunts.Count == 0)
		{
			return "";
		}

		return $"Best hunt {UiNumbers.Text(authorHunts.Max(record => record.AuthorMedals))} ATs";
	}

	private static void DrawBackend(ImGui gui, ImRect row, HealthStatus status)
	{
		Color32 colour = BackendColour(status);
		float size = gui.Style.Layout.TextSize * 0.85f;
		ImRect dot = row.TakeLeft(row.H * 0.6f, gui.Style.Layout.InnerSpacing, out ImRect text);

		gui.Canvas.Circle(dot.Center, dot.W * 0.3f, colour);
		UiText.Draw(gui, status.Name, UiText.Default(gui), text, size, 0f);
		UiText.Right(gui, status.Verdict, colour, text, size);
	}

	/// <summary>GTR, Steam and Zeepkist's server, one line each: a dot in its state's color, its name, and the verdict.</summary>
	private static void DrawHealth(ImGui gui, ImRect rect)
	{
		HealthService health = Plugin.Instance.Services.Health;
		float third = rect.H / 3f;

		DrawBackend(gui, new ImRect(rect.X, rect.Y + third * 2f, rect.W, third), health.GraphQl);
		DrawBackend(gui, new ImRect(rect.X, rect.Y + third, rect.W, third), health.Steam);
		DrawBackend(gui, new ImRect(rect.X, rect.Y, rect.W, third), health.Zeepkist);
	}

	/// <summary>One medal and its count, dim at zero. Returns where the next one starts.</summary>
	private static float DrawMedal(ImGui gui, ImRect rect, HuntMedal medal, int count)
	{
		float text = gui.Style.Layout.TextSize;
		float icon = rect.H * 0.9f;
		string number = UiNumbers.Text(count);
		float width = UiText.Width(gui, number, text);
		Color32 tint = count == 0 ? Color.Style.Text.Muted : Color.Style.Text.Strong;
		ImRect medalRect = new(rect.X, rect.Center.y - icon * 0.5f, icon, icon);

		UiWidgets.Medal(gui, medalRect, Plugin.Instance.Services.Medals.Of(medal), tint);
		UiText.Draw(gui, number, tint, new ImRect(medalRect.Right + 2f, rect.Y, width, rect.H), text, 0f);

		return medalRect.Right + 2f + width + UiMetrics.Gap(gui);
	}

	/// <summary>How many runs, then each medal from the world record down to bronze with how many levels earned it.</summary>
	private static void DrawMedals(ImGui gui, ImRect rect, MedalTally tally)
	{
		float text = gui.Style.Layout.TextSize;
		string runs = tally.Runs == 1 ? "1 HUNT" : $"{UiNumbers.Text(tally.Runs)} HUNTS";
		float runsWidth = UiText.Width(gui, runs, text) + UiMetrics.Gap(gui);
		float x = rect.X + runsWidth;

		UiText.Draw(gui, runs, Color.Style.Text.Section, rect, text, 0f);

		foreach (HuntMedal medal in MedalTally.Ladder)
		{
			x = DrawMedal(gui, new ImRect(x, rect.Y, rect.Right - x, rect.H), medal, tally.Of(medal));
		}
	}

	/// <summary>The name, and the best Author Time Hunt and the trophies at the right end of its line.</summary>
	private static void DrawName(ImGui gui, ImRect rect)
	{
		float text = gui.Style.Layout.TextSize;
		string best = string.Join("   ·   ", new[] { Best(), Trophies() }.Where(part => part.Length > 0));
		float bestWidth = UiText.Width(gui, best, text) + UiMetrics.Gap(gui);

		UiText.Draw(gui, best, Color.Style.Text.Muted, rect, text, 1f);
		UiText.Draw(
			gui,
			PlayerName().ToUpperInvariant(),
			Color.Style.Text.Strong,
			new ImRect(rect.X, rect.Y, rect.W - bestWidth, rect.H),
			text * 1.3f,
			0f
		);
	}

	/// <summary>The Steam profile picture in an author-purple frame; the author medal while Steam has not sent it.</summary>
	private static void DrawPicture(ImGui gui, ImRect rect)
	{
		Texture2D picture = Plugin.Instance.Services.Avatar.Picture();

		if (picture == null)
		{
			UiWidgets.Medal(gui, rect, Plugin.Instance.Services.Medals.Of(HuntMedal.Author), Color.Style.Surface.White);
			return;
		}

		gui.Canvas.Rect(rect, Color.Zeepkist.Medal.Author, rect.H * 0.08f);
		gui.Image(picture, rect.WithPadding(2f), true);
	}

	private static MedalTally Tally()
	{
		IReadOnlyList<RunRecord> records = Plugin.Instance.Services.History.Records;

		if (_tally != null && _tally.Runs == records.Count)
		{
			return _tally;
		}

		_tally = new MedalTally(records);

		return _tally;
	}

	/// <summary>How many of the trophies there are this machine has earned, the way a console counts them.</summary>
	private static string Trophies()
	{
		TrophyCabinet cabinet = Plugin.Instance.Services.Trophies;
		int earned = TrophyCatalog.Collectible.Count(kind => cabinet.Of(kind.Title) != null);

		return $"{UiNumbers.Text(earned)} / {UiNumbers.Text(TrophyCatalog.Collectible.Count)} trophies";
	}
}
