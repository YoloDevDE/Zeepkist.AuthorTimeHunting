using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Cards;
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
	private const float _scoreSeconds = 1f;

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

	/// <summary>How long the player can say no before the hunt of a decided duel ends.</summary>
	private const float _closeSeconds = 30f;

	/// <summary>How long the player can say no before they go back to the lobby the duel began in.</summary>
	private const float _returnSeconds = 10f;

	private readonly TickBehaviour _behaviour;

	private readonly ModServices _services;

	/// <summary>When the hunt ends or the player goes back, or null while nothing is about to happen.</summary>
	private float? _closesAt;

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
		Controls = new DuelControls(this, services);
		_behaviour = TickBehaviour.Create(nameof(DuelService), Tick);
	}

	public DuelPhase Phase { get; private set; } = DuelPhase.Idle;

	/// <summary>Pause, restart, end and broken level, which the players only have together.</summary>
	public DuelControls Controls { get; }

	/// <summary>The player's own hunt of the duel, or null before it.</summary>
	public AthController Run => _run;

	/// <summary>Everyone the player duels with.</summary>
	public IReadOnlyList<DuelRival> Rivals => _rivals;

	/// <summary>The player's own score.</summary>
	public DuelScore Score { get; private set; } = new();

	public RunSettings Rules { get; private set; }

	/// <summary>How the duel went, once it is over: "You won the duel! You 5 - Akane 3".</summary>
	public string Outcome { get; private set; }

	/// <summary>The lobby the last duel began in, where its players come back together.</summary>
	public string MeetingLobbyId { get; private set; }

	/// <summary>How many seconds are left to say no to what happens next, or null while nothing does.</summary>
	public int? ClosesIn =>
		_closesAt == null ? null : Mathf.Max(0, Mathf.CeilToInt(_closesAt.Value - Time.unscaledTime));

	/// <summary>Whether there are scores to show: from the start of the player's hunt until they are done with the duel.</summary>
	public bool ShowsScores => Phase is DuelPhase.Racing or DuelPhase.Decided;

	/// <summary>Whether the player still fights for the duel, so ending the hunt gives it up.</summary>
	public bool IsRacing => Phase == DuelPhase.Racing && !Score.Over;

	/// <summary>The hunt the duel is played as.</summary>
	public Gamemode Gamemode =>
		_services.Gamemodes.Recognize(Rules) ?? _services.Gamemodes.Resolve(_gamemodeId, Rules);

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

	/// <summary>
	///     Start on the Play page: the player picks an opponent from the lobby, for a duel by the rules set there. Outside a
	///     lobby ATH opens a private one first.
	/// </summary>
	public void Choose()
	{
		string problem = IsBusy ? "Finish what you are doing first" : ProblemWith(_services.Gamemodes.Setup);

		if (problem != null)
		{
			FrogNotification.Warn(problem, _noteSeconds);
			return;
		}

		if (!GameStateObserver.IsInOnlineLobby)
		{
			AthRequests.OpenDuelLobby();
			return;
		}

		MoveTo(DuelPhase.Choosing);
	}

	/// <summary>The lobby ATH opened for a duel stands: the player waits there for an opponent.</summary>
	public void ChooseHere()
	{
		if (IsBusy || !GameStateObserver.IsInOnlineLobby)
		{
			return;
		}

		MoveTo(DuelPhase.Choosing);
	}

	/// <summary>The same for /ath duel, by the Duel's own rules unless the Play page has a duel set up already.</summary>
	public void ChooseFromChat()
	{
		GamemodeRegistry registry = _services.Gamemodes;

		// A multiplayer hunt being set up plays by the picked rules, so they stay while the player is busy.
		if (!IsBusy && !registry.Setup.Duel)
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

		_levels = await DrawAsync();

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

	/// <summary>Says yes, to a challenge or to what the opponent asks for in the duel. The chat command can come without any challenge to say yes to.</summary>
	public void Accept()
	{
		if (Controls.Vote?.Own == false)
		{
			Controls.Answer(true);
			return;
		}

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

	/// <summary>No to what happens next: the hunt goes on after the duel, or the player stays where they are.</summary>
	public void Stay()
	{
		_closesAt = null;

		if (Phase != DuelPhase.Returning)
		{
			return;
		}

		End(DuelEnd.Finished);
	}

	/// <summary>Not waiting for the countdown: the hunt ends, or the player goes back to the lobby.</summary>
	public void CloseNow()
	{
		if (Phase == DuelPhase.Returning)
		{
			End(DuelEnd.Finished);
			_services.CloseMenus();
			AthRequests.ReturnToDuelLobby();
			return;
		}

		if (Phase != DuelPhase.Decided || !IsOnScreen)
		{
			return;
		}

		_closesAt = null;
		AthRequests.Stop();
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

	/// <summary>Says something to every other player.</summary>
	public void Send(DuelMessage message)
	{
		foreach (DuelRival rival in _rivals)
		{
			rival.Send(message);
		}
	}

	/// <summary>Both agreed to start over: the same rules on other levels.</summary>
	public void Restart(List<LevelItem> levels)
	{
		_levels = levels;
		_run = null;
		Score = new DuelScore();
		Controls.Reset();

		foreach (DuelRival rival in _rivals)
		{
			rival.Score = new DuelScore();
			rival.HeardAt = Time.unscaledTime;
		}

		MoveTo(DuelPhase.Starting);
		AthRequests.Restart();
	}

	/// <summary>Throws a card at the opponent. It counts from their next level on.</summary>
	public void Throw(HuntCard card)
	{
		Logger.LogInfo($"DuelService: The player throws '{card.Name}'.");
		Send(new DuelMessage { Kind = DuelMessageKind.Card, Card = card.Id });
		FrogNotification.Success($"You threw {card.Name}", _noteSeconds);
	}

	/// <summary>Why these rules make no duel, or null when they do.</summary>
	private static string ProblemWith(RunSettings rules)
	{
		if (rules.Multiplayer || !rules.RandomPlaylist)
		{
			return "A duel needs random levels";
		}

		if (!rules.Timed && rules.EndTargets == 0 && rules.EndLevels == 0)
		{
			return "A duel needs an end: a time, medals or levels";
		}

		return null;
	}

	/// <summary>Levels for a duel by its rules, or none when there are none to get.</summary>
	public async Task<List<LevelItem>> DrawAsync()
	{
		RandomLevelService pool = new(_services.GraphQL, _services.LocalLevelCache, Rules);
		List<LevelItem> levels = [];

		try
		{
			for (int attempt = 0; attempt < _drawAttempts && levels.Count < _levelCount; attempt++)
			{
				levels.AddRange(await pool.GetRandomLevelsAsync());
			}
		}
		catch (Exception e)
		{
			Logger.LogError($"DuelService: Could not draw the levels: {e.Message}");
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
		Controls.Reset();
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
				Take(rival, message.Score);
				break;
			case DuelMessageKind.Ask when rival != null && Phase == DuelPhase.Racing:
				Controls.OnAsked(rival, message.Ask, Playable(message.Levels));
				break;
			case DuelMessageKind.Answer when rival != null && Phase == DuelPhase.Racing:
				Controls.OnAnswered(rival, message.Ask, message.Agrees);
				break;
			case DuelMessageKind.Resume when rival != null:
				Controls.OnResumed();
				break;
			case DuelMessageKind.Card when rival != null:
				OnCard(rival, HuntCards.Of(message.Card));
				break;
		}
	}

	private void Take(DuelRival rival, DuelScore score)
	{
		string news = ShowsScores ? DuelNews.Of(rival.Name, rival.Score, score) : null;

		rival.Score = score;

		if (news == null)
		{
			return;
		}

		FrogNotification.Info(news, _noteSeconds);
	}

	/// <summary>The opponent throws a card at the player.</summary>
	private void OnCard(DuelRival rival, HuntCard card)
	{
		if (!IsRacing || !IsOnScreen || !Rules.DealsCards || !DuelCards.CanBeThrown(card))
		{
			return;
		}

		if (card.Effect == CardEffect.LoseLife && _run.Ctx.LivesLeft <= 1)
		{
			FrogNotification.Info($"{rival.Name} threw {card.Name}, but your last life is safe", _noteSeconds);
			return;
		}

		_run.Ctx.Cards.Play(card, _run.Ctx.LevelNumber + 1);
		_services.Sounds.Stamp();
		Logger.LogInfo($"DuelService: {rival.SteamId} throws '{card.Name}' at the player.");
		FrogNotification.Error($"{rival.Name} throws {card.Name} at you! {card.Span(card.Levels)}", _noteSeconds);
	}

	/// <summary>The levels another player sent that can be played, or null when they sent none.</summary>
	private static List<LevelItem> Playable(List<LevelItem> levels)
	{
		return levels?.Where(level => !string.IsNullOrEmpty(level?.FileUid)).Take(_levelCount).ToList();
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
		List<LevelItem> levels = Playable(challenge.Levels);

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
				Drop(rival, "gave up");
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

	private void Drop(DuelRival rival, string how)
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
		MeetingLobbyId = GameStateObserver.LobbyId;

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
				CloseInTime();
				break;
			case DuelPhase.Returning when HasMovedOn():
				End(DuelEnd.Finished);
				break;
			case DuelPhase.Returning:
				CloseInTime();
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
			Outcome = "You gave up the duel.";
			FrogNotification.Info(Outcome, _noteSeconds);
			Leave(DuelEnd.GaveUp);
			return;
		}

		SendScore(news);
		Controls.Tick();

		foreach (DuelRival rival in _rivals.Where(IsSilent).ToList())
		{
			Drop(rival, "lost the connection");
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

		DuelScore next = DuelScoreReader.Read(_run.Ctx, Score);
		bool news = next.IsNewsAfter(Score);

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
		Send(new DuelMessage { Kind = DuelMessageKind.Score, Score = Score });
	}

	/// <summary>Says how it went. A hunt still on ends with a lost duel; after a won one it does unless the player says no.</summary>
	private void Decide(DuelResult result)
	{
		MoveTo(DuelPhase.Decided);
		Controls.Reset();
		Logger.LogInfo($"DuelService: {result} with {Score.Targets} targets after {Score.SpentMs} ms.");

		switch (result)
		{
			case DuelResult.Won:
				Outcome = $"You won the duel! {Standing()}";
				FrogNotification.Gold(Outcome, _noteSeconds);
				break;
			case DuelResult.Lost:
				Outcome = $"You lost the duel. {Standing()}";
				FrogNotification.Error(Outcome, _noteSeconds);
				break;
			default:
				Outcome = $"The duel is a draw. {Standing()}";
				FrogNotification.Info(Outcome, _noteSeconds);
				break;
		}

		if (!IsOnScreen || _run.Ctx.IsOver)
		{
			return;
		}

		if (result == DuelResult.Lost)
		{
			_run.EndEarly();
			return;
		}

		_closesAt = Time.unscaledTime + _closeSeconds;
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
			CloseOver();
			return;
		}

		Score.Over = true;
		SendScore(true);
		Leave(DuelEnd.Finished);
	}

	/// <summary>A hunt that is over ends for good once its recap is closed.</summary>
	private void CloseOver()
	{
		if (!_run.Ctx.IsOver)
		{
			return;
		}

		_closesAt = null;

		if (!_run.Ctx.RecapShown || _services.Recap.Visible)
		{
			return;
		}

		AthRequests.Stop();
	}

	/// <summary>The countdown back to the lobby waits while the player reads the recap or is in the ATH Menu.</summary>
	private void CloseInTime()
	{
		if (Phase == DuelPhase.Returning && (_services.Recap.Visible || _services.Menu.Visible))
		{
			_closesAt = Time.unscaledTime + _returnSeconds;
			return;
		}

		if (_closesAt == null || Time.unscaledTime < _closesAt)
		{
			return;
		}

		CloseNow();
	}

	/// <summary>
	///     The player is done with the duel. Everyone goes back to the lobby it began in, whose host never left it. Who went
	///     out to the menus stays there.
	/// </summary>
	private void Leave(DuelEnd reason)
	{
		End(reason);

		if (MeetingLobbyId == null || !GameStateObserver.IsInOnlineLobby || GameStateObserver.LobbyId == MeetingLobbyId)
		{
			return;
		}

		MoveTo(DuelPhase.Returning);
		_closesAt = Time.unscaledTime + _returnSeconds;
	}

	private void End(DuelEnd reason)
	{
		_closesAt = null;

		foreach (DuelRival rival in _rivals)
		{
			rival.HangUp(reason);
			_socket?.HangUp(rival.SteamId, reason);
		}

		_socket?.Rivals.Clear();
		_rivals = [];
		_levels = [];
		_run = null;
		Controls.Reset();
		MoveTo(DuelPhase.Idle);
	}
}
