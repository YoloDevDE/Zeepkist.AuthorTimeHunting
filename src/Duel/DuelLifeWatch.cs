using System.Collections.Generic;
using Imui.Core;

namespace AuthorTimeHunting.Duel;

/// <summary>Notices on the Duel Progress when a player loses a life, and keeps what plays for it.</summary>
public class DuelLifeWatch
{
	/// <summary>The lives every player had last, by name.</summary>
	private readonly Dictionary<string, int> _lives = new();

	private readonly Dictionary<string, DuelLifeLoss> _losses = new();

	public void DrawWaves(ImGui gui, ImRect window)
	{
		foreach (DuelLifeLoss loss in _losses.Values)
		{
			loss.DrawWave(gui, window);
		}
	}

	/// <summary>Called every frame. Hands every player the loss that plays for them, or null.</summary>
	public void Follow(IReadOnlyList<DuelEntry> entries)
	{
		foreach (DuelEntry entry in entries)
		{
			entry.Loss = LossOf(entry);
		}
	}

	/// <summary>The duel is off the screen, and the next one starts with lives of its own.</summary>
	public void Forget()
	{
		_lives.Clear();
		_losses.Clear();
	}

	private DuelLifeLoss LossOf(DuelEntry entry)
	{
		int lives = entry.Score.Lives ?? 0;

		if (_lives.TryGetValue(entry.Name, out int before) && lives < before)
		{
			_losses[entry.Name] = new DuelLifeLoss();
		}

		_lives[entry.Name] = lives;

		return _losses.TryGetValue(entry.Name, out DuelLifeLoss loss) && !loss.IsOver ? loss : null;
	}
}
