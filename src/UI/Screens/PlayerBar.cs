using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Steamworks;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The strip at the bottom of the menu, as a console game shows who is playing: the author medal as an emblem,
///     the player's name, their best Author Time Hunt and what this machine has recorded, and whether the backends
///     are up.
/// </summary>
public static class PlayerBar
{
	/// <summary>How tall the bar is, in rows.</summary>
	private const float _rows = 2.2f;

	private const string _authorGoal = "Author";

	public static float Height(ImGui gui)
	{
		return gui.GetRowHeight() * _rows;
	}

	public static void Draw(ImGui gui, ImRect rect)
	{
		float pad = UiMetrics.Gap(gui);
		float row = gui.GetRowHeight();
		ImRect inner = rect.WithPadding(pad * 0.5f);
		ImRect emblem = inner.TakeLeft(inner.H, pad, out ImRect rest);
		ImRect health = rest.TakeRight(Mathf.Min(rest.W * 0.3f, row * 9f), pad, out ImRect words);

		gui.Canvas.Rect(rect, Color.Style.Surface.Panel, pad * 0.6f);
		gui.Canvas.Rect(new ImRect(rect.X, rect.Top - 2f, rect.W, 2f), Color.Zeepkist.Medal.Author);
		UiWidgets.Medal(gui, emblem, Plugin.Instance.Services.Medals.Of(HuntMedal.Author), Color.Style.Surface.White);
		UiText.Draw(gui, PlayerName().ToUpperInvariant(), Color.Style.Text.Strong,
			new ImRect(words.X, words.Center.y, words.W, words.H * 0.5f), gui.Style.Layout.TextSize * 1.3f, 0f);
		UiText.Draw(gui, Bests(), Color.Style.Text.Muted, new ImRect(words.X, words.Y, words.W, words.H * 0.5f),
			gui.Style.Layout.TextSize, 0f);
		DrawHealth(gui, health);
	}

	private static string PlayerName()
	{
		string name = ZeepkistNetwork.LocalPlayer?.Username;

		if (!string.IsNullOrEmpty(name))
		{
			return name;
		}

		return SteamClient.IsValid ? SteamClient.Name : "Player";
	}

	/// <summary>The best Author Time Hunt, how many hunts there were and the author medals they took together.</summary>
	private static string Bests()
	{
		IReadOnlyList<RunRecord> records = Plugin.Instance.Services.History.Records;
		List<RunRecord> authorHunts = records.Where(record => record.Goal == null || record.Goal == _authorGoal)
			.ToList();

		if (records.Count == 0)
		{
			return "No hunts yet. Your best one shows here.";
		}

		int best = authorHunts.Where(record => !record.Aborted).Select(record => record.AuthorMedals)
			.DefaultIfEmpty(0).Max();
		int total = authorHunts.Sum(record => record.AuthorMedals);

		return $"Best hunt {best} ATs   ·   {records.Count} hunts   ·   {total} ATs in all";
	}

	/// <summary>Both backends, one line each: a dot in its state's color, its name, and the verdict.</summary>
	private static void DrawHealth(ImGui gui, ImRect rect)
	{
		HealthService health = Plugin.Instance.Services.Health;
		float half = rect.H * 0.5f;

		DrawBackend(gui, new ImRect(rect.X, rect.Y + half, rect.W, half), health.GraphQl);
		DrawBackend(gui, new ImRect(rect.X, rect.Y, rect.W, half), health.Gtr);
	}

	private static void DrawBackend(ImGui gui, ImRect row, HealthStatus status)
	{
		Color32 colour = BackendColour(status);
		ImRect dot = row.TakeLeft(row.H * 0.6f, gui.Style.Layout.InnerSpacing, out ImRect text);

		gui.Canvas.Circle(dot.Center, dot.W * 0.3f, colour);
		UiText.Left(gui, status.Name, UiText.Default(gui), text);
		UiText.Right(gui, status.Verdict, colour, text, gui.Style.Layout.TextSize);
	}

	private static Color32 BackendColour(HealthStatus status)
	{
		if (!status.Checked)
		{
			return Color.Style.Text.Muted;
		}

		return status.IsUp ? Color.Style.Status.Good : Color.Style.Status.Danger;
	}
}
