using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Start;

/// <summary>
///     The level the lobby is about to load, as much of it as is known before it loads.
///     The times come from the run's level pool; a time nobody knows yet is a dash.
/// </summary>
public class NextLevelView
{
	private const string _unknown = "-";

	public string LevelUid { get; private set; }

	/// <summary>The workshop item the level is in, or 0 when nobody said.</summary>
	public ulong WorkshopId { get; private set; }

	public string Name { get; private set; }

	public string Author { get; private set; }

	/// <summary>The time the hunt is after on this level, and the one below it that earns the free skip.</summary>
	public string TargetTime { get; private set; }

	public string SkipTime { get; private set; }

	public HuntMedal Goal { get; private set; }

	public HuntMedal SkipMedal { get; private set; }

	/// <summary>Whether a medal under the target skips for free. Without one, only the target is shown.</summary>
	public bool HasSkipMedal => SkipMedal != Goal;

	public static NextLevelView From(IHuntRun run)
	{
		OnlineZeeplevel queued = Queued();

		if (queued == null || string.IsNullOrEmpty(queued.UID))
		{
			return null;
		}

		return Of(queued, run?.Drawn(queued.UID), SettingsOf(run));
	}

	/// <summary><paramref name="known" /> is what the level pool knows of the level, or null.</summary>
	public static NextLevelView Of(OnlineZeeplevel level, LevelItem known, RunSettings settings)
	{
		return new NextLevelView
		{
			LevelUid = level.UID,
			WorkshopId = level.WorkshopID,
			Name = level.Name,
			Author = level.Author,
			TargetTime = Formatted(settings.HuntTimeOf(settings.Goal, known)),
			SkipTime = Formatted(known?.TimeOf(settings.SkipMedal)),
			Goal = settings.Goal,
			SkipMedal = settings.SkipMedal
		};
	}

	/// <summary>The next level of a multiplayer hunt as its server message carries it, the times already written out.</summary>
	public static NextLevelView FromMessage(string uid, string name, string author, string targetTime, string skipTime,
		ulong workshopId)
	{
		return new NextLevelView
		{
			LevelUid = uid,
			WorkshopId = workshopId,
			Name = name,
			Author = author,
			TargetTime = targetTime,
			SkipTime = skipTime
		};
	}

	/// <summary>Puts the medals the times stand for on it, which the server message leaves out.</summary>
	public NextLevelView WithRules(RunSettings settings)
	{
		Goal = settings.Goal;
		SkipMedal = settings.SkipMedal;

		return this;
	}

	/// <summary>
	///     The hunt's first level, known before the lobby has queued anything: the next one on a fixed playlist, or
	///     the first one of its own pool. A resumed run starts on the level it was left on.
	/// </summary>
	public static NextLevelView FirstOf(AthController run)
	{
		Level resumed = run?.Ctx.ResumedLevel;
		RunSettings settings = SettingsOf(run);

		if (resumed != null)
		{
			return new NextLevelView
			{
				LevelUid = resumed.LevelUid,
				Name = resumed.Name,
				Author = resumed.Author,
				TargetTime = Formatted((float)resumed.TargetTime),
				SkipTime = Formatted((float)resumed.SkipTime),
				Goal = settings.Goal,
				SkipMedal = settings.SkipMedal
			};
		}

		if (run != null && !settings.RandomPlaylist)
		{
			return FromPlaylist(run.Ctx.Levels.Count, settings);
		}

		LevelItem first = run?.RandomLevels.First;

		if (first == null || string.IsNullOrEmpty(first.FileUid))
		{
			return null;
		}

		return new NextLevelView
		{
			LevelUid = first.FileUid,
			Name = first.Name,
			Author = first.FileAuthor,
			TargetTime = Formatted(settings.HuntTimeOf(settings.Goal, first)),
			SkipTime = Formatted(first.TimeOf(settings.SkipMedal)),
			Goal = settings.Goal,
			SkipMedal = settings.SkipMedal
		};
	}

	/// <summary>A level of a fixed playlist. Its times are only known once it loads.</summary>
	private static NextLevelView FromPlaylist(int index, RunSettings settings)
	{
		if (index >= settings.Playlist.Count)
		{
			return null;
		}

		OnlineZeeplevel level = settings.Playlist[index];

		return new NextLevelView
		{
			LevelUid = level.UID,
			Name = level.Name,
			Author = level.Author,
			TargetTime = _unknown,
			SkipTime = _unknown,
			Goal = settings.Goal,
			SkipMedal = settings.SkipMedal
		};
	}

	/// <summary>Without a run, the view names the author and gold medals.</summary>
	private static RunSettings SettingsOf(IHuntRun run)
	{
		return run?.Ctx.Settings ?? new RunSettings();
	}

	private static OnlineZeeplevel Queued()
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;

		if (lobby?.Playlist == null || lobby.Playlist.Count == 0)
		{
			return null;
		}

		int index = lobby.NextPlaylistIndex;

		if (index < 0 || index >= lobby.Playlist.Count)
		{
			return null;
		}

		return lobby.Playlist[index];
	}

	private static string Formatted(float? seconds)
	{
		if (seconds == null || seconds <= 0f)
		{
			return _unknown;
		}

		return TimeFormatter.FormatTime(seconds.Value);
	}
}
