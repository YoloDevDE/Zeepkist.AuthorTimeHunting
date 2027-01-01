using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Community;

/// <summary>
///     Knows who in a multiplayer hunt is past the finish. The game lets their run time go on there and tells only the
///     server, so the other cars are watched driving through it.
/// </summary>
public class FinishWatch : IDisposable
{
	/// <summary>How near to a finish the driver's head counts as in it, for a car that is only seen a few times a second.</summary>
	private const float _headRadius = 1f;

	/// <summary>How far a run time has to fall to be a new attempt and not the network.</summary>
	private const float _newAttemptSeconds = 0.5f;

	private readonly TickBehaviour _behaviour;

	/// <summary>How often everyone finished the level being raced, by Steam id.</summary>
	private readonly Dictionary<ulong, int> _finishes = new();

	private readonly Dictionary<ulong, GhostRun> _runs = new();

	private readonly CommunityWatch _watch;

	public FinishWatch(CommunityWatch watch)
	{
		_watch = watch;
		_behaviour = TickBehaviour.Create(nameof(FinishWatch), Tick);
	}

	public void Dispose()
	{
		if (_behaviour != null)
		{
			Object.Destroy(_behaviour.gameObject);
		}
	}

	/// <summary>Whether the player finished the attempt they are on. The next one starts over.</summary>
	public bool HasFinished(ZeepkistNetworkPlayer player)
	{
		if (player.IsLocal)
		{
			return GameStateObserver.HasFinished;
		}

		return _runs.TryGetValue(player.SteamID, out GhostRun run) && run.Finished;
	}

	/// <summary>How long the player has been on the attempt they are driving, 0 in its countdown. Null while they drive none.</summary>
	public float? RunTimeOf(ZeepkistNetworkPlayer player)
	{
		if (player.Zeepkist == null || player.Zeepkist.isDead || player.Zeepkist.isPhotoMode || HasFinished(player))
		{
			return null;
		}

		return player.IsLocal ? Mathf.Max(0f, (float)GameStateObserver.RunTime) : player.Zeepkist.displayRuntime;
	}

	/// <summary>How often the player finished the level being raced, as far as this player saw.</summary>
	public int CountOf(ulong steamId)
	{
		return _finishes.TryGetValue(steamId, out int finishes) ? finishes : 0;
	}

	public void NoteFinish(ulong steamId)
	{
		_finishes[steamId] = CountOf(steamId) + 1;
	}

	public void NewLevel()
	{
		_finishes.Clear();
	}

	private void Tick()
	{
		if (_watch.Message == null || !GameStateObserver.IsRacing)
		{
			_runs.Clear();
			return;
		}

		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList)
		{
			Follow(player);
		}
	}

	/// <summary>Without a run time the player is dead, in photo mode or in the countdown, which says nothing yet.</summary>
	private void Follow(ZeepkistNetworkPlayer player)
	{
		if (player.IsLocal || player.Zeepkist == null || player.Zeepkist.displayRuntime <= 0f)
		{
			return;
		}

		SetupModelCar car = player.Zeepkist.ghostModel;

		if (car == null || car.hatParent == null)
		{
			return;
		}

		float time = player.Zeepkist.displayRuntime;
		float best = player.CurrentResult?.Time ?? 0f;
		Vector3 head = car.hatParent.position;
		GhostRun run = RunOf(player.SteamID, time, best, head);

		run.Started = run.Started || !CrossesFinish(head, head);

		if (!run.Finished && (IsNewBest(run, time, best) || (run.Started && CrossesFinish(run.Head, head))))
		{
			run.Finished = true;
			NoteFinish(player.SteamID);
			Logger.LogDebug($"FinishWatch: {player.SteamID} is in the finish at {time:F2}.");
		}

		run.RunTime = time;
		run.Best = best;
		run.Head = head;
	}

	/// <summary>The attempt seen last, or a new one once the run time started over.</summary>
	private GhostRun RunOf(ulong steamId, float time, float best, Vector3 head)
	{
		if (_runs.TryGetValue(steamId, out GhostRun run) && time >= run.RunTime - _newAttemptSeconds)
		{
			return run;
		}

		run = new GhostRun { Head = head, Best = best };
		_runs[steamId] = run;

		return run;
	}

	/// <summary>Whether the attempt set a new best time. One longer than the attempt comes from the one before.</summary>
	private static bool IsNewBest(GhostRun run, float time, float best)
	{
		return best > 0f && best != run.Best && best <= time + _newAttemptSeconds;
	}

	private static bool CrossesFinish(Vector3 from, Vector3 to)
	{
		return Physics.OverlapCapsule(from, to, _headRadius, Physics.AllLayers, QueryTriggerInteraction.Collide)
			.Any(IsFinish);
	}

	private static bool IsFinish(Collider collider)
	{
		BlockTriggerFinishOrCheckpoint trigger = collider.GetComponent<BlockTriggerFinishOrCheckpoint>();

		return trigger != null && trigger.enabled && trigger.isFinish;
	}
}
