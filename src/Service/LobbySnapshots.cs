using System;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using ZeepSDK.Storage;

namespace AuthorTimeHunting.Service;

/// <summary>
///     The player's part in the multiplayer hunt that is still going, kept on disk while it is played, so it can go on after a lost
///     connection or a crash.
/// </summary>
public class LobbySnapshots
{
	/// <summary>How old it can be and still be worth a way back: a lobby rarely plays on for longer.</summary>
	private static readonly TimeSpan _worthIt = TimeSpan.FromHours(1);

	private readonly string _name = Developer.Developer.File("reconnect");

	private readonly IModStorage _storage;

	/// <summary>The last write, done beside the game so it never holds up a frame.</summary>
	private Task _writing = Task.CompletedTask;

	public LobbySnapshots(IModStorage storage)
	{
		_storage = storage;
		Saved = storage.JsonFileExists(_name) ? storage.LoadFromJson<LobbySnapshot>(_name) : null;
	}

	/// <summary>The hunt as last written, or null when there is none.</summary>
	public LobbySnapshot Saved { get; private set; }

	/// <summary>Whether the lobby may still play the hunt.</summary>
	public bool IsFresh => Saved?.Run != null && DateTime.Now - Saved.Run.SavedAt < _worthIt;

	public void Keep(LobbySnapshot snapshot)
	{
		Saved = snapshot;
		Flush();
		_writing = Task.Run(() => _storage.SaveToJson(_name, snapshot));
	}

	/// <summary>Waits until the last write is on disk.</summary>
	public void Flush()
	{
		_writing.Wait();
	}

	/// <summary>The hunt is through, and the history has it.</summary>
	public void Clear()
	{
		Saved = null;
		Flush();

		if (!_storage.JsonFileExists(_name))
		{
			return;
		}

		_storage.DeleteJsonFile(_name);
	}
}
