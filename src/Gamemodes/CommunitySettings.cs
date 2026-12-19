using System.Collections.Generic;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>The rules the host sets for a Community Medal Hunt on the Play page.</summary>
public class CommunitySettings
{
	public HuntMedal Goal { get; set; } = HuntMedal.Author;

	public int DurationMinutes { get; set; } = 60;

	/// <summary>Random workshop levels, or the saved <see cref="Playlist" /> in its order.</summary>
	public bool RandomPlaylist { get; set; } = true;

	public PlaylistSaveJSON Playlist { get; set; }

	public LevelAdvance Advance { get; set; } = LevelAdvance.SnipeWindow;

	public int SnipeSeconds { get; set; } = 30;

	/// <summary>How long a level runs on a fixed timer, and at most on a quota.</summary>
	public int LevelMinutes { get; set; } = 5;

	public int QuotaPercent { get; set; } = 50;

	public int DurationMs => DurationMinutes * 60000;

	/// <summary>The rules as they stand now, so changing them on the Play page does not reach a running hunt.</summary>
	public CommunitySettings Copy()
	{
		return (CommunitySettings)MemberwiseClone();
	}

	public List<OnlineZeeplevel> Levels()
	{
		return Playlist == null ? [] : [.. Playlist.levels];
	}
}
