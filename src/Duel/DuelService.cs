using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.Util;
using Steamworks;
using UnityEngine;
using ZeepkistClient;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     A duel: players who meet in one lobby, then hunt the same levels each in a lobby of their own and tell each other
///     their scores over Steam. Every player sends their own score to every other one, so nobody is in charge.
/// </summary>
public class DuelService : IDisposable
{
	/// <summary>Which of a player's Steam connections is the duel's. The multiplayer hunt has another.</summary>
	private const int _port = 3111;

	private const string _gamemodeId = "duel";

	private const float _tickSeconds = 0.1f;

	/// <summary>How often the score goes out without any news, so the others see that the player is still there.</summary>
	private const float _scoreSeconds = 2f;

	/// <summary>How long a player can be silent before they count as gone.</summary>
	private const float _silenceSeconds = 120f;

	/// <summary>How long Steam gets to reach the other player's ATH.</summary>
	private const float _reachSeconds = 25f;

	/// <summary>How long the host waits for the other one to leave the lobby before opening a new one as well.</summary>
	private const float _splitSeconds = 20f;

	private const float _listenRetrySeconds = 60f;

	/// <summary>How many levels the challenger draws. More than anyone plays in a hunt.</summary>
	private const int _levelCount = 100;

	private const int _drawAttempts = 3;

	private const float _noteSeconds = 6f;

	private readonly TickBehaviour _behaviour;

	private readonly ModServices _services;

	private List<LevelItem> _levels = [];

	private float _listenAt;

	private float _phaseAt;

	private List<DuelRival> _rivals = [];

	private AthController _run;

	private float _sentAt;

	private DuelSocket _socket;

	private float _tickAt;

	public DuelService(ModServices services)
	{
		_services = services;
		_behaviour = TickBehaviour.Create(nameof(DuelService), Tick);
	}

	public DuelPhase Phase { get; private set; } = DuelPhase.Idle;

	/// <summary>Everyone the player duels with.</summary>
	public IReadOnlyList<DuelRival> Rivals => _rivals;

	/// <summary>The player's own score.</summary>
	public DuelScore Score { get; private set; } = new();

	public RunSettings Rules { get; private set; }

	/// <summary>The hunt the duel is played as.</summary>
	public Gamemode Gamemode => _services.Gamemodes.Resolve(_gamemodeId, Rules);

	/// <summary>Whether the duel's hunt is on screen, so its scores are worth showing.</summary>
	public bool IsOnScreen => _run != null && _services.SoloRun == _run;

	/// <summary>Whether something else keeps the player from a duel.</summary>
	private bool IsBusy =>
		Phase != DuelPhase.Idle || _services.SoloRun != null || _services.Loading.Visible || _services.Snapshots.Saved != null
		|| StateMasterCommunityHunt.IsActive || _services.Link.SetupCode != null;

	public void Dispose()
	{
		if (_behaviour != null)
		{
			Object.Destroy(_behaviour.gameObject);
		}

		if (!SteamClient.IsValid)
		{
			return;
		}

		End(Score.Over ? DuelEnd.Finished : DuelEnd.GaveUp);
		StopListening();
	}

	/// <summary>Start on the Play page: the player picks an opponent from the lobby, for a duel by the rules set there.</summary>
	public void Choose()
	{
		string problem = IsBusy ? "Finish what you are doing first" : ProblemWith(_services.Gamemodes.Setup);

		if (problem == null && !GameStateObserver.IsInOnlineLobby)
		{
			problem = "Meet in a lobby first, then start the duel there";
		}

		if (problem != null)
		{
			FrogNotification.Warn(problem, _noteSeconds);
			return;
		}

		MoveTo(DuelPhase.Choosing);
	}

	/// <summary>The same for /ath duel, by the Duel's own rules unless the Play page has a duel set up already.</summary>
	public void ChooseFromChat()
	{
		GamemodeRegistry registry = _services.Gamemodes;

		// A multiplayer hunt being set up plays by the picked rules, so they stay while the player is busy.
		if (!IsBusy && !registry.GroupOf(registry.Selected).Duel)
		{
			registry.Pick(registry.Resolve(_gamemodeId));
		}

		Choose();
	}

	/// <summary>Draws the levels and sends the challenge.</summary>
	public async void Challenge(ZeepkistNetworkPlayer player)
	{
		DuelRival rival = new(player.SteamID, player.GetTaggedUsername());

		Prepare(rival, _services.Gamemodes.Setup.Copy());
		MoveTo(DuelPhase.Waiting);

		try
		{
			_levels = await DrawAsync(Rules);
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelService: Could not draw the levels: {e.Message}");
			_levels = [];
		}

		if (Phase != DuelPhase.Waiting || !_rivals.Contains(rival))
		{
			return;
		}

		if (_levels.Count == 0)
		{
			FrogNotification.Error("Could not get levels for the duel, try again in a moment", _noteSeconds);
			End(DuelEnd.TakenBack);
			return;
		}

		_phaseAt = Time.unscaledTime;
		rival.Call(_port,
			new DuelMessage
			{
				Kind = DuelMessageKind.Challenge,
				Version = MyPluginInfo.PLUGIN_VERSION,
				RuleCode = _services.Gamemodes.CodeOf(Rules),
				Levels = _levels
			});
	}

	/// <summary>Says yes. The chat command can come without any challenge to say yes to.</summary>
	public void Accept()
	{
		if (Phase != DuelPhase.Asked)
		{
			FrogNotification.Warn("Nobody is challenging you right now", _noteSeconds);
			return;
		}

		MoveTo(DuelPhase.Accepted);
		_rivals[0].Call(_port, new DuelMessage { Kind = DuelMessageKind.Accept });
	}

	public void Decline()
	{
		End(DuelEnd.Declined);
	}

	/// <summary>The challenger thought better of it, before or after picking someone.</summary>
	public void Cancel()
	{
		End(DuelEnd.TakenBack);
	}

	/// <summary>The hunt did not start, or could not: the player's part in the duel is over before it began.</summary>
	public void DropStart()
	{
		if (Phase is not (DuelPhase.Splitting or DuelPhase.Starting))
		{
			return;
		}

		Logger.LogInfo("DuelService: The duel's hunt did not start.");
		End(DuelEnd.GaveUp);
	}

	/// <summary>The level pool for the duel's hunt, which hands out the shared levels first.</summary>
	public RandomLevelService Levels()
	{
		RandomLevelService pool = new(_services.GraphQL, _services.LocalLevelCache, Rules);

		pool.HandOutFirst(_levels);

		return pool;
	}

	/// <summary>Why these rules make no duel, or null when they do.</summary>
	private static string ProblemWith(RunSettings rules)
	{
		if (rules.Multiplayer || !rules.RandomPlaylist)
		{
			return "A duel needs random levels";
		}

		if (rules.Cards)
		{
			return "A duel has no cards yet - they would give each of you other levels";
		}

		if (!rules.Timed && rules.EndTargets == 0 && rules.EndLevels == 0)
		{
			return "A duel needs an end: a time, medals or levels";
		}

		return null;
	}

	private async Task<List<LevelItem>> DrawAsync(RunSettings rules)
	{
		RandomLevelService pool = new(_services.GraphQL, _services.LocalLevelCache, rules);
		List<LevelItem> levels = [];

		for (int attempt = 0; attempt < _drawAttempts && levels.Count < _levelCount; attempt++)
		{
			levels.AddRange(await pool.GetRandomLevelsAsync());
		}

		return levels.GroupBy(level => level.FileUid).Select(copies => copies.First()).Take(_levelCount).ToList();
	}

	private void Prepare(DuelRival rival, RunSettings rules)
	{
		// Rerolling the first level would leave the others on another one.
		rules.Rerolls = 0;
		Rules = rules;
		Score = new DuelScore();
		_rivals = [rival];
		_run = null;
		_socket?.Rivals.Add(rival.SteamId);
	}

	private void MoveTo(DuelPhase phase)
	{
		Logger.LogInfo($"DuelService: {Phase} -> {phase}.");
		Phase = phase;
		_phaseAt = Time.unscaledTime;
	}

	private void Tick()
	{
		if (Time.unscaledTime < _tickAt || !SteamClient.IsValid)
		{
			return;
		}

		_tickAt = Time.unscaledTime + _tickSeconds;

		if (!GameStateObserver.IsInOnlineLobby && Phase == DuelPhase.Idle)
		{
			StopListening();
			return;
		}

		if (_socket == null && !Listen())
		{
			return;
		}

		foreach (DuelLetter letter in _socket.TakeLetters())
		{
			Read(letter);
		}

		foreach (DuelHangUp hangUp in _socket.TakeHangUps())
		{
			OnHungUp(hangUp.From, hangUp.Reason);
		}

		foreach (DuelRival rival in _rivals.ToList())
		{
			TickRival(rival);
		}

		TickPhase();
	}

	private void TickRival(DuelRival rival)
	{
		DuelEnd? reason = rival.Tick(_port);

		if (reason == null)
		{
			return;
		}

		OnHungUp(rival.SteamId, reason.Value);
	}

	private bool Listen()
	{
		if (Time.unscaledTime < _listenAt)
		{
			return false;
		}

		try
		{
			_socket = SteamNetworkingSockets.CreateRelaySocket<DuelSocket>(_port);
			_socket.Rivals.UnionWith(_rivals.Select(rival => rival.SteamId));
			return true;
		}
		catch (Exception e)
		{
			Logger.LogWarning($"DuelService: Steam opened no socket, nobody can challenge the player: {e.Message}");
			_listenAt = Time.unscaledTime + _listenRetrySeconds;
			return false;
		}
	}

	private void StopListening()
	{
		_socket?.Shut();
		_socket = null;
	}

	private DuelRival RivalOf(ulong steamId)
	{
		return _rivals.FirstOrDefault(rival => rival.SteamId == steamId);
	}

	private void Read(DuelLetter letter)
	{
		DuelMessage message = DuelMessage.Read(letter.Text);
		DuelRival rival = RivalOf(letter.From);

		if (rival != null)
		{
			rival.HeardAt = Time.unscaledTime;
		}

		switch (message?.Kind)
		{
			case DuelMessageKind.Challenge:
				OnChallenged(letter.From, message, rival);
				break;
			case DuelMessageKind.Accept or DuelMessageKind.Score when rival != null && Phase == DuelPhase.Waiting:
				Begin();
				break;
			case DuelMessageKind.Score when rival != null && message.Score != null:
				rival.Score = message.Score;
				break;
		}
	}

	/// <summary>A challenge comes again whenever its connection does, which changes nothing.</summary>
	private void OnChallenged(ulong from, DuelMessage challenge, DuelRival known)
	{
		if (known != null && Phase != DuelPhase.Waiting)
		{
			return;
		}

		ZeepkistNetworkPlayer player = ZeepkistNetwork.PlayerList?.FirstOrDefault(other => other.SteamID == from);

		if (IsBusy || player == null)
		{
			_socket.HangUp(from, DuelEnd.Busy);
			return;
		}

		RunSettings rules = RulesOf(challenge);
		List<LevelItem> levels = challenge.Levels?.Where(level => !string.IsNullOrEmpty(level?.FileUid)).Take(_levelCount)
			.ToList();

		if (rules == null || levels == null || levels.Count == 0 || ProblemWith(rules) != null)
		{
			Logger.LogWarning($"DuelService: {from} challenged from ATH {challenge.Version}, which does not fit this one.");
			FrogNotification.Warn($"{player.GetTaggedUsername()} wants a duel, but you have different versions of ATH",
				_noteSeconds);
			_socket.HangUp(from, DuelEnd.OtherVersion);
			return;
		}

		Prepare(new DuelRival(from, player.GetTaggedUsername()), rules);
		_levels = levels;
		MoveTo(DuelPhase.Asked);
		_services.Sounds.Question();
	}

	/// <summary>The challenge's rules, or null when another version of ATH may mean others by them.</summary>
	private RunSettings RulesOf(DuelMessage challenge)
	{
		return challenge.Version == MyPluginInfo.PLUGIN_VERSION ? _services.Gamemodes.ParseCode(challenge.RuleCode) : null;
	}

	private void OnHungUp(ulong from, DuelEnd reason)
	{
		DuelRival rival = RivalOf(from);

		if (rival == null || rival.Gone)
		{
			return;
		}

		switch (reason)
		{
			case DuelEnd.Declined:
				CallOff($"{rival.Name} does not want to duel");
				break;
			case DuelEnd.Busy:
				CallOff($"{rival.Name} is busy right now");
				break;
			case DuelEnd.OtherVersion:
				CallOff($"{rival.Name} has another version of ATH");
				break;
			case DuelEnd.TakenBack:
				CallOff($"{rival.Name} took the challenge back");
				break;
			case DuelEnd.GaveUp:
				Leave(rival, "gave up");
				break;
			case DuelEnd.Finished:
				rival.Score.Over = true;
				rival.HangUp(DuelEnd.Finished);
				break;
		}
	}

	/// <summary>No duel comes of it. Only before it is on: later the same reasons mean nothing.</summary>
	private void CallOff(string why)
	{
		if (Phase is not (DuelPhase.Waiting or DuelPhase.Asked or DuelPhase.Accepted))
		{
			return;
		}

		FrogNotification.Warn(why, _noteSeconds);
		End(DuelEnd.TakenBack);
	}

	private void Leave(DuelRival rival, string how)
	{
		rival.Gone = true;
		rival.HangUp(DuelEnd.Finished);
		FrogNotification.Info($"{rival.Name} {how}", _noteSeconds);

		if (Phase is not (DuelPhase.Splitting or DuelPhase.Starting) || _rivals.Any(other => !other.Gone))
		{
			return;
		}

		End(DuelEnd.Finished);
	}

	private void Begin()
	{
		MoveTo(DuelPhase.Splitting);

		foreach (DuelRival rival in _rivals)
		{
			rival.HeardAt = Time.unscaledTime;
			rival.Call(_port, new DuelMessage { Kind = DuelMessageKind.Accept });
		}

		_services.CloseMenus();
		FrogNotification.Success("The duel is on! ATH splits the lobby now", _noteSeconds);
	}

	private void TickPhase()
	{
		switch (Phase)
		{
			case DuelPhase.Choosing or DuelPhase.Waiting or DuelPhase.Asked when HasMovedOn():
				End(DuelEnd.Busy);
				break;
			case DuelPhase.Waiting:
				CheckReached();
				break;
			case DuelPhase.Accepted when _rivals[0].IsReached:
				Begin();
				break;
			case DuelPhase.Accepted:
				CheckReached();
				break;
			case DuelPhase.Splitting:
				Split();
				break;
			case DuelPhase.Starting:
				TakeRun();
				SendScore(false);
				break;
			case DuelPhase.Racing:
				Race();
				break;
			case DuelPhase.Decided:
				SendScore(FollowRun());
				CloseDecided();
				break;
		}
	}

	/// <summary>The player left the lobby or started a hunt with the question still open.</summary>
	private bool HasMovedOn()
	{
		return !GameStateObserver.IsInOnlineLobby || _services.SoloRun != null || _services.Loading.Visible
		       || StateMasterCommunityHunt.IsActive;
	}

	/// <summary>Steam finds nobody at the other end of a connection to a player without this ATH.</summary>
	private void CheckReached()
	{
		if (_rivals[0].IsReached || _levels.Count == 0 || Time.unscaledTime - _phaseAt < _reachSeconds)
		{
			return;
		}

		CallOff($"Could not reach {_rivals[0].Name}. Both of you need this version of ATH");
	}

	/// <summary>
	///     The host of a lobby without anyone else keeps it: the others leave for one of their own. In a fuller lobby the host
	///     opens a new one too, so nobody else is dragged into the hunt.
	/// </summary>
	private void Split()
	{
		SendScore(false);

		if (HostsOnlyRivals() && Time.unscaledTime - _phaseAt < _splitSeconds)
		{
			return;
		}

		if (GameStateObserver.IsLobbyHost && ZeepkistNetwork.PlayerList.Count == 1)
		{
			ZeepkistNetwork.CurrentLobby.UpdateVisibility(false);
		}

		MoveTo(DuelPhase.Starting);
		AthRequests.StartDuel();
	}

	/// <summary>Whether the player hosts a lobby with nobody but the duel's players in it, and one of them is still there.</summary>
	private bool HostsOnlyRivals()
	{
		if (!GameStateObserver.IsLobbyHost)
		{
			return false;
		}

		List<ZeepkistNetworkPlayer> others = ZeepkistNetwork.PlayerList.Where(player => !player.IsLocal).ToList();

		return others.Count > 0 && others.All(player => RivalOf(player.SteamID) != null);
	}

	private void TakeRun()
	{
		if (_services.SoloRun == null)
		{
			return;
		}

		_run = _services.SoloRun;
		MoveTo(DuelPhase.Racing);
	}

	private void Race()
	{
		bool news = FollowRun();

		if (!IsOnScreen && !Score.Over)
		{
			Logger.LogInfo("DuelService: The player left the duel's hunt.");
			FrogNotification.Info("You gave up the duel", _noteSeconds);
			End(DuelEnd.GaveUp);
			return;
		}

		SendScore(news);

		foreach (DuelRival rival in _rivals.Where(IsSilent).ToList())
		{
			Leave(rival, "lost the connection");
		}

		DuelResult result = DuelJudge.Of(Score, _rivals.Where(rival => !rival.Gone).Select(rival => rival.Score).ToList(),
			Rules.EndTargets);

		if (result == DuelResult.Open)
		{
			return;
		}

		Decide(result);
	}

	private static bool IsSilent(DuelRival rival)
	{
		return !rival.Gone && !rival.Score.Over && Time.unscaledTime - rival.HeardAt > _silenceSeconds;
	}

	/// <summary>Takes the score over from the hunt. Says whether there is more to tell than a clock running on.</summary>
	private bool FollowRun()
	{
		if (!IsOnScreen || Score.Over)
		{
			return false;
		}

		int spent = _run.Ctx.SpentMs;
		int targets = _run.Ctx.AuthorMedals;
		DuelScore next = new()
		{
			Targets = targets,
			Level = _run.Ctx.LevelNumber,
			SpentMs = spent,
			LastTargetMs = targets == Score.Targets ? Score.LastTargetMs : spent,
			Over = _run.Ctx.IsOver
		};
		bool news = next.Targets != Score.Targets || next.Level != Score.Level || next.Over;

		Score = next;

		return news;
	}

	private void SendScore(bool news)
	{
		if (!news && Time.unscaledTime - _sentAt < _scoreSeconds)
		{
			return;
		}

		_sentAt = Time.unscaledTime;

		foreach (DuelRival rival in _rivals)
		{
			rival.Send(new DuelMessage { Kind = DuelMessageKind.Score, Score = Score });
		}
	}

	/// <summary>Says how it went. A hunt still on ends with a lost duel; after a won one it can go on.</summary>
	private void Decide(DuelResult result)
	{
		MoveTo(DuelPhase.Decided);
		Logger.LogInfo($"DuelService: {result} with {Score.Targets} targets after {Score.SpentMs} ms.");

		switch (result)
		{
			case DuelResult.Won:
				FrogNotification.Gold($"You won the duel! {Standing()}", _noteSeconds);
				break;
			case DuelResult.Lost:
				FrogNotification.Error($"You lost the duel. {Standing()}", _noteSeconds);
				break;
			default:
				FrogNotification.Info($"The duel is a draw. {Standing()}", _noteSeconds);
				break;
		}

		if (result != DuelResult.Lost || !IsOnScreen)
		{
			return;
		}

		_run.EndEarly();
	}

	/// <summary>"You 7 - Akane 10".</summary>
	private string Standing()
	{
		return string.Join(" - ", _rivals.Select(rival => $"{rival.Name} {rival.Score.Targets}").Prepend($"You {Score.Targets}"));
	}

	/// <summary>The scores stay up as long as the duel's hunt does. Then the others get the last one, and the lines go down.</summary>
	private void CloseDecided()
	{
		if (IsOnScreen)
		{
			return;
		}

		Score.Over = true;
		SendScore(true);
		End(DuelEnd.Finished);
	}

	private void End(DuelEnd reason)
	{
		foreach (DuelRival rival in _rivals)
		{
			rival.HangUp(reason);
			_socket?.HangUp(rival.SteamId, reason);
		}

		_socket?.Rivals.Clear();
		_rivals = [];
		_levels = [];
		_run = null;
		MoveTo(DuelPhase.Idle);
	}
}
