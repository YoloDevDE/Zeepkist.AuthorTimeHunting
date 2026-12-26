using System.Linq;
using AuthorTimeHunting.UI.Toolkit;
using TMPro;
using UnityEngine;

namespace AuthorTimeHunting.Ranking;

/// <summary>
///     One row of the live ranking on its way to a new place: its text slides over from where it was. The text moves
///     by its margins, so the game's layout is left alone.
/// </summary>
public class RankingMove
{
	private const float _slideSeconds = 0.45f;

	private readonly Transform _from;

	private readonly Vector4[] _margins;

	private readonly GUI_OnlineLeaderboardPosition _row;

	private readonly float _startedAt;

	private readonly TMP_Text[] _texts;

	public RankingMove(GUI_OnlineLeaderboardPosition row, GUI_OnlineLeaderboardPosition from, string id)
	{
		_row = row;
		_from = from.transform;
		_startedAt = Time.unscaledTime;
		_texts = row.GetComponentsInChildren<TMP_Text>(true);
		_margins = _texts.Select(text => text.margin).ToArray();
		Id = id;
	}

	/// <summary>Who or which medal is moving, as <see cref="RankingRow.Id" /> says.</summary>
	public string Id { get; }

	/// <summary>Whether the row is gone with its game, or has slid in.</summary>
	public bool Done => _row == null || Time.unscaledTime - _startedAt >= _slideSeconds;

	public void Step()
	{
		float left = 1f - UiMotion.Ease(Mathf.Clamp01((Time.unscaledTime - _startedAt) / _slideSeconds));

		for (int i = 0; i < _texts.Length; i++)
		{
			Offset(i, left);
		}
	}

	/// <summary>Puts the text back in its place, as if it had never moved.</summary>
	public void Restore()
	{
		if (_row == null)
		{
			return;
		}

		for (int i = 0; i < _texts.Length; i++)
		{
			_texts[i].margin = _margins[i];
		}
	}

	/// <summary>
	///     Moves a text <paramref name="share" /> of the way back toward the row it came from: a top margin shifts it
	///     up as much as the bottom one gives way.
	/// </summary>
	private void Offset(int index, float share)
	{
		TMP_Text text = _texts[index];
		float from = text.rectTransform.InverseTransformPoint(_from.position).y;
		float here = text.rectTransform.InverseTransformPoint(_row.transform.position).y;
		float up = (from - here) * share;
		Vector4 margin = _margins[index];

		text.margin = new Vector4(margin.x, margin.y - up, margin.z, margin.w + up);
	}
}
