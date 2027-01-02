using System;
using System.Collections.Generic;
using System.Linq;

namespace AuthorTimeHunting.Community;

/// <summary>Who took the medal of the level being raced after the first one did, with how much time they had left.</summary>
public class SnipeLog
{
	private const int _flashes = 4;

	/// <summary>How long a sniper's name flashes on the Team Panel, and how often in that time.</summary>
	private static readonly TimeSpan _flashShown = TimeSpan.FromSeconds(2.4);

	private readonly Dictionary<ulong, DateTime> _flashedAt = new();

	private readonly HashSet<ulong> _known = [];

	private readonly Dictionary<ulong, TimeSpan> _left = new();

	/// <summary>Whether the level was followed before: who has the medal already when a player joins is no news.</summary>
	private bool _following;

	/// <summary>Lets the player's name flash.</summary>
	public void Flash(ulong steamId)
	{
		_flashedAt[steamId] = DateTime.UtcNow;
	}

	/// <summary>Everyone with the medal, first one first, and what the snipe <paramref name="window" /> has left, or null.</summary>
	public void Follow(IReadOnlyList<ulong> medalists, TimeSpan? window)
	{
		bool isNews = _following && window > TimeSpan.Zero;

		_following = true;

		foreach (ulong steamId in medalists.Skip(1).Where(_known.Add).Where(_ => isNews))
		{
			_left[steamId] = window.Value;
			Flash(steamId);
		}
	}

	/// <summary>How far the player's name is lit up right now: 0 not at all, 1 fully.</summary>
	public float GlowOf(ulong steamId)
	{
		if (!_flashedAt.TryGetValue(steamId, out DateTime since) || DateTime.UtcNow - since > _flashShown)
		{
			return 0f;
		}

		double progress = (DateTime.UtcNow - since).TotalSeconds / _flashShown.TotalSeconds;

		return (float)Math.Abs(Math.Sin(progress * Math.PI * _flashes));
	}

	/// <summary>What the window had left as the player took the medal, or null for no snipe.</summary>
	public TimeSpan? LeftOf(ulong steamId)
	{
		return _left.TryGetValue(steamId, out TimeSpan left) ? left : null;
	}

	public void NewLevel()
	{
		_flashedAt.Clear();
		_known.Clear();
		_left.Clear();
		_following = false;
	}
}
