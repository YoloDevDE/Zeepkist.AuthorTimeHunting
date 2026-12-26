using UnityEngine;

namespace AuthorTimeHunting.GameUi;

/// <summary>The frame hook for <see cref="RaceTimeDisplay" />.</summary>
public class RaceTimeBehaviour : MonoBehaviour
{
	private RaceTimeDisplay _owner;

	private void LateUpdate()
	{
		_owner.LateUpdate();
	}

	public void Bind(RaceTimeDisplay owner)
	{
		_owner = owner;
	}
}
