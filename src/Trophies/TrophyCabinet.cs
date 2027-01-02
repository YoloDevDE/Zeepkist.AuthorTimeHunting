using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Service;
using ZeepSDK.Storage;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     Every trophy this machine's runs have earned, counted, in one JSON file in the mod's storage. It outlives the
///     match history, which forgets its oldest runs. The first time, it counts the trophies the history still has.
/// </summary>
public class TrophyCabinet
{
	private readonly MatchHistoryService _history;

	/// <summary>The file's name in the mod's storage, without its extension.</summary>
	private readonly string _name = Developer.Developer.File("trophies");

	private readonly IModStorage _storage;

	private List<TrophyRecord> _records;

	public TrophyCabinet(IModStorage storage, MatchHistoryService history)
	{
		_storage = storage;
		_history = history;
	}

	public IReadOnlyList<TrophyRecord> Records => _records ??= Load();

	/// <summary>How many trophies were earned for the first time since the trophy collection was last open.</summary>
	public int Unseen => Records.Count(record => record.IsNew);

	/// <summary>Forgets every trophy. The file moves to the deleted ones. False when it could not, and everything stays.</summary>
	public bool Clear()
	{
		if (!ProgressVault.MoveToDeleted(_name))
		{
			return false;
		}

		_records = [];

		return true;
	}

	/// <summary>Counts one run's trophies, each once however often the run earned it.</summary>
	public void Collect(IEnumerable<string> titles, DateTime earnedAt)
	{
		List<TrophyRecord> records = _records ??= Load();

		foreach (string title in titles.Distinct())
		{
			Earn(records, title, earnedAt);
		}

		_storage.SaveToJson(_name, records);
	}

	/// <summary>The trophy collection showed every trophy: none is news any more.</summary>
	public void MarkSeen()
	{
		List<TrophyRecord> records = _records ??= Load();

		if (records.All(record => record.Seen == record.Count))
		{
			return;
		}

		records.ForEach(record => record.Seen = record.Count);
		_storage.SaveToJson(_name, records);
	}

	/// <summary>The trophy's record, or null while it is not earned. Devmode can show every trophy as earned.</summary>
	public TrophyRecord Of(string title)
	{
		TrophyRecord record = Records.FirstOrDefault(record => record.Title == title);

		if (record != null || !Developer.Developer.ShowAllTrophies)
		{
			return record;
		}

		return new TrophyRecord
		{
			Title = title,
			Count = 1,
			Seen = 1,
			FirstEarned = DateTime.Today,
			LastEarned = DateTime.Today,
		};
	}

	private static void Earn(List<TrophyRecord> records, string title, DateTime earnedAt)
	{
		TrophyRecord record = records.FirstOrDefault(known => known.Title == title);

		if (record == null)
		{
			records.Add(new TrophyRecord { Title = title, Count = 1, FirstEarned = earnedAt, LastEarned = earnedAt });
			return;
		}

		record.Count++;
		record.LastEarned = earnedAt;
	}

	/// <summary>The trophies of every run the history still has, oldest first, already seen: they are not news.</summary>
	private List<TrophyRecord> FromHistory()
	{
		List<TrophyRecord> records = [];

		foreach (RunRecord run in _history.Records.Where(run => run.Awards != null).OrderBy(run => run.EndedAt))
		{
			run.Awards.Select(award => TrophyCatalog.CurrentTitle(award.Title))
				.Distinct()
				.ToList()
				.ForEach(title => Earn(records, title, run.EndedAt));
		}

		records.ForEach(record => record.Seen = record.Count);

		return records;
	}

	private List<TrophyRecord> Load()
	{
		if (_storage.JsonFileExists(_name))
		{
			List<TrophyRecord> stored =
				_storage.LoadFromJson<List<TrophyRecord>>(_name)?.Where(record => record != null).ToList() ?? [];

			stored.ForEach(record => record.Title = TrophyCatalog.CurrentTitle(record.Title));

			return stored;
		}

		List<TrophyRecord> counted = FromHistory();

		_storage.SaveToJson(_name, counted);

		return counted;
	}
}
