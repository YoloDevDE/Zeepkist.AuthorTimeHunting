using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Start;

/// <summary>
///     What the Start Window shows for a resumed run instead of the guide: the level it was left on, big, with how
///     it went there, and the run so far.
/// </summary>
public class ResumeBrief
{
	/// <summary>Heights in lines: a section's label, the level's block, one row of stat tiles.</summary>
	private const float _labelLines = 0.75f;

	private const float _levelLines = 4.6f;
	private const float _tileLines = 1.6f;

	/// <summary>The room between the two sections, in lines.</summary>
	private const float _sectionGapLines = 0.45f;

	private const float _thumbnailAspect = 16f / 9f;

	/// <summary>Sizes as a multiple of the theme's text.</summary>
	private const float _labelSize = 0.75f;

	private const float _nameSize = 1.3f;
	private const float _valueSize = 1.2f;
	private const float _captionSize = 0.7f;

	/// <summary>The room inside a tile, as a share of its height.</summary>
	private const float _padShare = 0.12f;

	private const int _levelColumns = 4;

	private const int _runColumns = 5;

	private const string _none = "-";

	private readonly AthCtx _ctx;

	private readonly MedalArt _medals;

	private readonly RunSettings _settings;

	public ResumeBrief(RunSnapshot saved, MedalArt medals)
	{
		_ctx = new AthCtx(saved);
		_medals = medals;
		_settings = saved.Settings;
	}

	/// <summary>How tall the whole brief is, in lines.</summary>
	public float Lines => _labelLines * 2f + LevelLines + _sectionGapLines + _tileLines;

	/// <summary>A run left between two levels has no level to show, only a line saying so.</summary>
	private float LevelLines => _ctx.ResumedLevel == null ? 1f : _levelLines;

	public void Draw(ImGui gui, UiColumn body)
	{
		Label(gui, body, "WHERE YOU LEFT OFF");
		DrawLevel(gui, body.Row(LevelLines));
		body.Space(_sectionGapLines);

		Label(gui, body, "THE RUN SO FAR");
		DrawRun(gui, body.Row(_tileLines));
	}

	private static void Label(ImGui gui, UiColumn body, string text)
	{
		UiText.Draw(gui, text, UiText.Muted(gui), body.Row(_labelLines), gui.Style.Layout.TextSize * _labelSize, 0f);
	}

	/// <summary>The level's picture on the left; its name, the times to beat and how it went so far beside it.</summary>
	private void DrawLevel(ImGui gui, ImRect block)
	{
		Level level = _ctx.ResumedLevel;

		if (level == null)
		{
			UiText.Left(gui, "Left between two levels - the next one is drawn fresh.", UiText.Default(gui), block);
			return;
		}

		float picture = block.H * _thumbnailAspect;
		float gap = gui.Style.Layout.Spacing * 4f;
		float x = block.X + picture + gap;
		UiColumn side = new(new ImRect(x, block.Y, block.Right - x, block.H), block.H / _levelLines);
		float text = gui.Style.Layout.TextSize;

		DrawPicture(gui, new ImRect(block.X, block.Y, picture, block.H), level.LevelUid);
		UiText.Draw(gui, level.Name, Color.Style.Text.LevelName, side.Row(1.2f), text * _nameSize, 0f);
		UiText.Draw(gui, "by " + level.Author, Color.Style.Text.AuthorName, side.Row(0.8f), text * 0.9f, 0f);
		DrawTargets(gui, side.Row(0.9f), level);
		side.Space(0.1f);
		DrawLevelTiles(gui, side.Row(_tileLines), level);
	}

	private static void DrawPicture(ImGui gui, ImRect rect, string levelUid)
	{
		Texture2D picture = LevelThumbnails.Get(levelUid);

		if (picture == null)
		{
			gui.Canvas.Rect(rect, Color.Style.Surface.Track, rect.H * 0.05f);
			return;
		}

		gui.Image(picture, rect, true);
	}

	/// <summary>The time the hunt is after and the one that earns the free skip, if there is one, each with its medal.</summary>
	private void DrawTargets(ImGui gui, ImRect row, Level level)
	{
		ImRect target = new(row.X, row.Y, row.W * 0.5f, row.H);
		ImRect skip = new(row.X + row.W * 0.5f, row.Y, row.W * 0.5f, row.H);

		Target(gui, target, _medals.Of(_settings.Goal), level.TargetTime, Color.Zeepkist.Medal.AuthorText);

		if (!_settings.HasSkipMedal)
		{
			return;
		}

		Target(gui, skip, _medals.Of(_settings.SkipMedal), level.SkipTime, Color.Zeepkist.Medal.Gold);
	}

	private static void Target(ImGui gui, ImRect row, Texture2D medal, double seconds, Color32 colour)
	{
		float icon = row.H * 1.3f;

		UiWidgets.Medal(gui, new ImRect(row.X, row.Y, row.H, row.H), medal, colour);
		UiText.Left(gui, Time(seconds), colour, new ImRect(row.X + icon, row.Y, row.W - icon, row.H));
	}

	private void DrawLevelTiles(ImGui gui, ImRect row, Level level)
	{
		Tile(gui, UiWidgets.Column(gui, row, 0, _levelColumns), _settings.AttemptsText(level.Attempt), "Attempts",
			Color.Style.Text.Strong);
		Tile(gui, UiWidgets.Column(gui, row, 1, _levelColumns), UiNumbers.Text(level.Crashes), "Crashes",
			Color.Style.Text.Strong);
		Tile(gui, UiWidgets.Column(gui, row, 2, _levelColumns), Time(level.PersonalBestTime), "Your best",
			BestColour(level.Status));
		Tile(gui, UiWidgets.Column(gui, row, 3, _levelColumns),
			TimeFormatter.FormatDuration((int)level.GetPlayDuration().TotalMilliseconds), "Time on it",
			Color.Style.Text.Strong);
	}

	/// <summary>How many levels, medals and skips the run has, the level it was left on included.</summary>
	private void DrawRun(ImGui gui, ImRect row)
	{
		List<Level> levels = [.. _ctx.Levels];

		if (_ctx.ResumedLevel != null)
		{
			levels.Add(_ctx.ResumedLevel);
		}

		int columns = _settings.HasSkipMedal ? _runColumns : _runColumns - 1;

		Tile(gui, UiWidgets.Column(gui, row, 0, columns), UiNumbers.Text(levels.Count), "Levels",
			Color.Style.Text.Strong);
		Tile(gui, UiWidgets.Column(gui, row, 1, columns),
			UiNumbers.Text(levels.Count(level => level.Status == LevelStatus.Target)), _settings.GoalName,
			Color.Zeepkist.Medal.AuthorText);
		Tile(gui, UiWidgets.Column(gui, row, columns - 2, columns), UiNumbers.Text(levels.Count(level => level.Skipped)),
			"Skips", Color.Style.Status.Penalty);
		Tile(gui, UiWidgets.Column(gui, row, columns - 1, columns), UiNumbers.Text(_ctx.AvaiableFreeSkips),
			"Free skips left", Color.Style.Status.FreeSkip);

		if (!_settings.HasSkipMedal)
		{
			return;
		}

		Tile(gui, UiWidgets.Column(gui, row, 2, columns),
			UiNumbers.Text(levels.Count(level => level.Status == LevelStatus.Second)), _settings.SkipName,
			Color.Zeepkist.Medal.Gold);
	}

	/// <summary>One number big in its color, what it counts small under it.</summary>
	private static void Tile(ImGui gui, ImRect tile, string value, string caption, Color32 colour)
	{
		float pad = tile.H * _padShare;
		float text = gui.Style.Layout.TextSize;
		ImRect inner = tile.WithPadding(pad);

		gui.Canvas.Rect(tile, Color.Style.Surface.Tile, pad);
		UiText.Centre(gui, value, colour, new ImRect(inner.X, inner.Y + inner.H * 0.4f, inner.W, inner.H * 0.6f),
			UiText.Fit(gui, value, text * _valueSize, inner.W));
		UiText.Centre(gui, caption, UiText.Muted(gui), new ImRect(inner.X, inner.Y, inner.W, inner.H * 0.4f),
			UiText.Fit(gui, caption, text * _captionSize, inner.W));
	}

	/// <summary>The best time in the color of the medal it earned.</summary>
	private static Color32 BestColour(LevelStatus status)
	{
		return status switch
		{
			LevelStatus.Target => Color.Zeepkist.Medal.AuthorText,
			LevelStatus.Second => Color.Zeepkist.Medal.Gold,
			_ => Color.Style.Text.Strong
		};
	}

	private static string Time(double seconds)
	{
		return seconds > 0d ? TimeFormatter.FormatTime(seconds) : _none;
	}
}
