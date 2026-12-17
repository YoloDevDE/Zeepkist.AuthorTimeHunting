using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ZeepSDK.UI;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>What a frame costs, and how much of that is ATH's own drawing - the Debug Panel's performance numbers.</summary>
public class FrameCost
{
	/// <summary>How much of each new frame goes into the average. Small, so the number settles instead of flickering.</summary>
	private const float _smoothing = 0.05f;

	/// <summary>How long garbage collections are counted before the count is shown.</summary>
	private const float _collectionSeconds = 1f;

	private int _collections;

	private float _collectionsSince;

	public FrameCost(IZeepGUIDrawer[] drawers)
	{
		Drawers = drawers.Select(drawer => new TimedDrawer(drawer)).ToList();
	}

	/// <summary>ATH's drawers, each wrapped in its timer. These are what get handed to ZeepSDK.</summary>
	public IReadOnlyList<TimedDrawer> Drawers { get; }

	public float FrameMs { get; private set; }

	public int CollectionsPerSecond { get; private set; }

	public float DrawMs => Drawers.Sum(drawer => drawer.AverageMs);

	/// <summary>Takes this frame's length in, and once a second the garbage collections since the last count.</summary>
	public void Sample()
	{
		FrameMs += (Time.unscaledDeltaTime * 1000f - FrameMs) * _smoothing;

		if (Time.unscaledTime - _collectionsSince < _collectionSeconds)
		{
			return;
		}

		int now = GC.CollectionCount(0);

		CollectionsPerSecond = now - _collections;
		_collections = now;
		_collectionsSince = Time.unscaledTime;
	}
}
