using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>Whether the mouse is in use: it moved a moment ago. A still mouse lets the HUD put its buttons away.</summary>
public class PointerActivity
{
	/// <summary>Pixels the pointer has to travel in a frame before it counts as having been moved.</summary>
	private const float _motionThreshold = 1.5f;

	/// <summary>How long a still pointer still counts as in use.</summary>
	private const float _restSeconds = 2.5f;

	private Vector3 _pointer;

	/// <summary>When the pointer last moved.</summary>
	private float _stirred;

	/// <summary>Asked once a frame: notes whether the pointer moved, and says whether it did within the last moments.</summary>
	public bool Active()
	{
		Vector3 now = Input.mousePosition;
		bool moved = (now - _pointer).sqrMagnitude > _motionThreshold * _motionThreshold;

		_pointer = now;

		if (moved)
		{
			_stirred = Time.unscaledTime;
		}

		return Time.unscaledTime - _stirred < _restSeconds;
	}
}
