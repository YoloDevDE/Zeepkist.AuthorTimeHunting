using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.States.Ath;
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

	/// <summary>How many levels the host draws. More than anyone plays in a hunt.</summary>
	private const int _levelCount = 100;

	private const int _drawAttempts = 3;

	private const float _noteSeconds = 6f;

	/// <summary>How long the player can say no before the hunt of a decided duel ends.</summary>
	private const float _closeSeconds = 30f;

	/// <summary>How long the player can say no before they go back to the lobby the duel began in.</summary>
	private const float _returnSeconds = 10f;

	/// <summary>How long who came to the duel's lobby can say no before they go back there to watch the host.</summary>
	private const float _watchSeconds = 3f;

	/// <summary>How often the player's hunt goes out until everyone has it.</summary>
	private const float _reportSeconds = 3f;

	/// <summary>How long the player waits for the others' hunts once the duel is decided.</summary>
	private const float _reportWaitSeconds = 20f;

	private readonly TickBehaviour _behaviour;

	/// <summary>The levels everyone agreed are broken.</summary>
	private readonly HashSet<string> _brokenLevels = [];

	private readonly ModServices _services;

	/// <summary>The second of the start's countdown that has beeped last.</summary>
	private int? _beeped;

	/// <summary>When the hunt ends or the player goes back, or null while nothing is about to happen.</summary>
	private float? _closesAt;

	/// <summary>Whether the recap of both is up, or was.</summary>
	private bool _compared;

	/// <summary>The levels for the next duel, drawn while the lobby waits for an opponent.</summary>
	private Task<List<LevelItem>> _drawn;

	private List<LevelItem> _levels = [];

	private float _listenAt;

	/// <summary>The lobby the duel began in.</summary>
	private string _meetingLobbyId;

	private float _phaseAt;

	/// <summary>The player's whole hunt once it is over.</summary>
	private RunRecord _report;

	/// <summary>When the player stops waiting for the opponent's whole hunt.</summary>
	private float _reportDueAt;

	private float _reportedAt;

	private DuelResult _result;

	/// <summary>Whether the recap or the wait may cover the last finish: the recap's countdown is through.</summary>
	private bool _revealed;

	private List<DuelRival> _rivals = [];

	/// <summary>How often the duel was started over.</summary>
	private int _round;

	private AthController _run;

	private float _sentAt;

	/// <summary>The winner does not wait until the opponent is through with their last level.</summary>
	private bool _skipsWait;

	private DuelSocket _socket;

	/// <summary>How it stood when the duel was decided. What the loser still takes does not change it.</summary>
	private string _standing;

	/// <summary>The player does not want to go back and watch.</summary>
	private bool _staysAway;

	private float _tickAt;

	/// <summary>When the player goes back to watch, or null while they do not.</summary>
	private float? _watchesAt;

	public DuelService(ModServices services)
	{
		_services = services;
		Controls = new DuelControls(this, services);
		Spectator = new DuelSpectator(services);
		_behaviour = TickBehaviour.Create(nameof(DuelService), Tick);
	}

	public DuelPhase Phase { get; private set; } = DuelPhase.Idle;

	/// <summary>Pause, restart, end and broken level, which the players only have together.</summary>
	public DuelControls Controls { get; }

	/// <summary>Whether everyone is ready for the first level.</summary>
	public DuelReadyCheck ReadyCheck { get; } = new();

	/// <summary>The player watching the opponent once their own hunt is over.</summary>
	public DuelSpectator Spectator { get; }

	/// <summary>The player's own hunt of the duel, or null before it.</summary>
	public AthController Run => _run;

	/// <summary>Everyone the player duels with.</summary>
	public IReadOnlyList<DuelRival> Rivals => _rivals;

	/// <summary>Whom the player waits for and compares with: the first one still in the duel.</summary>
	public DuelRival Opponent => _rivals.FirstOrDefault(rival => !rival.Gone);

	/// <summary>The player's own score.</summary>
	public DuelScore Score { get; private set; } = new();

	public RunSettings Rules { get; private set; }

	/// <summary>How the duel went, once it is over: "You won the duel! You 5 - Akane 3".</summary>
	public string Outcome { get; private set; }

	/// <summary>Why nothing came of the last challenge, or null.</summary>
	public string Note { get; private set; }

	/// <summary>The lobby the player hosts for a duel, or null.</summary>
	public DuelLobby Lobby { get; private set; }

	/// <summary>The invitation of the lobby's host, or null.</summary>
	public DuelInvite Invite { get; private set; }

	/// <summary>Whether the player closed the duel lobby's screen, which leaves a small window to open it again.</summary>
	public bool IsLobbyHidden { get; set; }

	/// <summary>Whether the duel is not on yet, so the duel lobby's screen is what counts.</summary>
	public bool IsBefore => Phase is DuelPhase.Hosting or DuelPhase.Invited or DuelPhase.Waiting or DuelPhase.Accepted;

	/// <summary>Whether the player hosted the duel's lobby. The other one comes back to them after it.</summary>
	public bool IsOpener { get; private set; }

	/// <summary>Why the player cannot join the duel they are invited to, or null when they can.</summary>
	public string JoinProblem
	{
		get
		{
			if (Invite?.Rules == null)
			{
				return
					$"{Invite?.Host.Name} has ATH {Invite?.Version}, you have {MyPluginInfo.PLUGIN_VERSION}. You both need the same one";
			}

			return _services.Snapshots.Saved == null ?
				null :
				"You have an unfinished hunt. Resume or end it in the ATH Menu first";
		}
	}

	/// <summary>The lobby the player goes back to after the duel: the one of who hosted it.</summary>
	public string ReturnLobbyId { get; private set; }

	/// <summary>Whether the player is about to go back to the host's lobby and watch.</summary>
	public bool GoesBack => _watchesAt != null;

	/// <summary>How many seconds are left to say no to what happens next, or null while nothing does.</summary>
	public int? ClosesIn => _closesAt == null ? null : Mathf.Max(0, Mathf.CeilToInt(_closesAt.Value - Time.unscaledTime));

	/// <summary>Whether there are scores to show: from the start of the player's hunt until they are done with the duel.</summary>
	public bool ShowsScores => Phase is DuelPhase.Racing or DuelPhase.Decided;

	/// <summary>Whether the player still fights for the duel, so ending the hunt gives it up.</summary>
	public bool IsRacing => Phase == DuelPhase.Racing && !Score.Over;

	/// <summary>Whether the recap of both comes in place of the player's own, once both are done.</summary>
	public bool HoldsRecap => ShowsScores && _run?.Ctx.IsOver == true && Opponent != null;

	/// <summary>Whether the player is done and has nothing to do but wait for the opponent.</summary>
	public bool IsWaiting => IsDone && IsRevealed;

	/// <summary>Whether the player lost, but still has the level they are on.</summary>
	public bool PlaysOn => Phase == DuelPhase.Decided && _run != null && _run.Ctx.DuelLost && !_run.Ctx.IsOver;

	/// <summary>Whether the player waits for an opponent who lost, but still has the level they are on.</summary>
	public bool RivalPlaysOn => Phase == DuelPhase.Decided && !_skipsWait && Opponent != null && !Opponent.Score.Over;

	/// <summary>The hunt the duel is played as.</summary>
	public Gamemode Gamemode => _services.Gamemodes.Recognize(Rules) ?? _services.Gamemodes.Resolve(_gamemodeId, Rules);

	/// <summary>Whether the duel's hunt is on screen, so its scores are worth showing.</summary>
	public bool IsOnScreen => _run != null && _services.SoloRun == _run;

	/// <summary>Whether the player's own hunt is over and the recap of both is still to come.</summary>
	private bool IsDone => HoldsRecap && !_compared && Controls.Vote == null && (IsOnScreen || Spectator.IsLost);

	/// <summary>Whether the recap or the wait may cover the last finish by now.</summary>
	private bool IsRevealed => !Spectator.IsTravelling && _revealed;

	/// <summary>Whether something else keeps the player from a duel.</summary>
	private bool IsBusy =>
		Phase is not (DuelPhase.Idle or DuelPhase.Invited) || _services.SoloRun != null || _services.Loading.Visible ||
		_services.Snapshots.Saved != null || StateMasterCommunityHunt.IsActive || _services.Link.SetupCode != null;

	/// <summary>Says yes in the chat, to what the opponent asks for in the duel or to an invitation.</summary>
	public void Accept()
	{
		if (Controls.Vote?.Own == false)
		{
			Controls.Answer(true);
			return;
		}

		if (Phase != DuelPhase.Invited)
		{
			FrogNotification.Warn("Nobody invites you to a duel right now", _noteSeconds);
			return;
		}

		if (JoinProblem != null)
		{
			FrogNotification.Warn(JoinProblem, _noteSeconds);
			return;
		}

		Invite.Joined = true;
	}

	/// <summary>The host calls the duel off, or the picked player does before it is on.</summary>
	public void Cancel()
	{
		End(DuelEnd.TakenBack);
	}

	/// <summary>
	///     Start on the Play page: the lobby the player hosts waits for an opponent, for a duel by the rules set there. Outside a
	///     lobby ATH opens a private one first, and in someone else's it asks whether to.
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

		_services.CloseMenus();

		if (!GameStateObserver.IsLobbyHost)
		{
			_services.LobbySetup.OfferNewLobby(true);
			return;
		}

		Host(_services.Gamemodes.Setup.Copy());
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

	/// <summary>The lobby ATH opened for a duel stands: the player waits there for an opponent.</summary>
	public void ChooseHere()
	{
		if (IsBusy || !GameStateObserver.IsLobbyHost)
		{
			return;
		}

		Host(_services.Gamemodes.Setup.Copy());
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

		if (PlaysOn)
		{
			_run.EndEarly();
			return;
		}

		AthRequests.Stop();
	}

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

	/// <summary>Whether everyone agreed that the level is broken, so it is left as soon as the player gets to it.</summary>
	public bool IsBroken(string levelUid)
	{
		return _brokenLevels.Contains(levelUid);
	}

	/// <summary>The invited player goes, back to the game's list of lobbies.</summary>
	public void LeaveLobby()
	{
		DropInvite(null);
		ZeepkistNetwork.Disconnect("Leave Duel Lobby");
	}

	/// <summary>Done waiting: the duel goes on without the player, whose score stays.</summary>
	public void LeaveWait()
	{
		if (IsOnScreen)
		{
			AthRequests.Stop();
			return;
		}

		Leave(DuelEnd.Finished);
	}

	/// <summary>The level pool for the duel's hunt, which hands out the shared levels first.</summary>
	public RandomLevelService Levels()
	{
		RandomLevelService pool = new(_services.GraphQL, _services.LocalLevelCache, Rules);

		pool.HandOutFirst(_levels);

		return pool;
	}

	/// <summary>A line the player typed in the chat, for everyone of the duel who is in another lobby and cannot read it there.</summary>
	public void PassOn(string typed)
	{
		if (_rivals.Count == 0 || !DuelChat.IsTalk(typed))
		{
			return;
		}

		DuelMessage message = new() { Kind = DuelMessageKind.Chat, Line = DuelChat.Clean(typed), Round = _round };

		foreach (DuelRival rival in _rivals.Where(rival => !IsHere(rival)))
		{
			rival.Send(message);
		}
	}

	/// <summary>Both agreed to start over: the same rules on other levels.</summary>
	public void Restart(List<LevelItem> levels)
	{
		_levels = levels;
		_round++;
		StartOver();

		foreach (DuelRival rival in _rivals)
		{
			rival.Score = new DuelScore();
			rival.Report = null;
			rival.ReportIsFinal = false;
			rival.HeardAt = Time.unscaledTime;
		}

		MoveTo(DuelPhase.Starting);
		AthRequests.Restart();
	}

	/// <summary>The player has seen their last finish, or wants to go on.</summary>
	public void Reveal()
	{
		_revealed = true;
	}

	/// <summary>Says something to every other player.</summary>
	public void Send(DuelMessage message)
	{
		message.Round = _round;

		foreach (DuelRival rival in _rivals)
		{
			rival.Send(message);
		}
	}

	/// <summary>The opponent's level is broken for the player as well, now or once they get to it.</summary>
	public void ShareBroken(string levelUid)
	{
		_brokenLevels.Add(levelUid);
	}

	/// <summary>The winner goes to the recap while the opponent still plays their last level.</summary>
	public void SkipWait()
	{
		_skipsWait = true;
	}

	/// <summary>Watches the opponent until they are done too.</summary>
	public void Spectate()
	{
		if (Opponent?.Score.LobbyId == null)
		{
			return;
		}

		Spectator.Start(Opponent);
	}

	/// <summary>The host starts the duel with a player who is ready: they get the challenge with its levels.</summary>
	public async void StartWith(DuelLobbyGuest guest)
	{
		if (Phase != DuelPhase.Hosting || guest.State != DuelGuestState.Ready)
		{
			return;
		}

		DuelRival rival = Lobby.Pick(guest);

		Prepare(rival, Rules);
		MoveTo(DuelPhase.Waiting);

		List<LevelItem> levels = await _drawn;

		if (levels.Count == 0)
		{
			levels = await DrawAsync();
		}

		if (Phase != DuelPhase.Waiting || !_rivals.Contains(rival))
		{
			return;
		}

		_levels = levels;

		if (_levels.Count == 0)
		{
			CallOff("Could not get levels for the duel, try again in a moment");
			return;
		}

		_phaseAt = Time.unscaledTime;
		rival.Say(
			_port,
			new DuelMessage
			{
				Kind = DuelMessageKind.Challenge,
				Version = MyPluginInfo.PLUGIN_VERSION,
				RuleCode = _services.Gamemodes.CodeOf(Rules),
				Levels = _levels,
			}
		);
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

	/// <summary>Who came to the duel's lobby stays in their own one instead of going back to watch.</summary>
	public void StayAway()
	{
		_staysAway = true;
	}

	/// <summary>Throws a card at the opponent. It counts from their next level on.</summary>
	public void Throw(HuntCard card)
	{
		Logger.LogInfo($"DuelService: The player throws '{card.Name}'.");
		Send(new DuelMessage { Kind = DuelMessageKind.Card, Card = card.Id });
		FrogNotification.Success($"You threw {card.Name}", _noteSeconds);
	}

	/// <summary>The invited player wants to play, or thought better of it.</summary>
	public void ToggleJoin()
	{
		if (Phase != DuelPhase.Invited || JoinProblem != null)
		{
			return;
		}

		Invite.Joined = !Invite.Joined;
	}

	/// <summary>Whether they are in the player's lobby, before the duel, after it, or to watch.</summary>
	private static bool IsHere(DuelRival rival)
	{
		return ZeepkistNetwork.PlayerList?.Any(player => player.SteamID == rival.SteamId) == true;
	}

	private static bool IsSilent(DuelRival rival)
	{
		return !rival.Gone && !rival.Score.Over && Time.unscaledTime - rival.HeardAt > _silenceSeconds;
	}

	/// <summary>The levels another player sent that can be played, or null when they sent none.</summary>
	private static List<LevelItem> Playable(List<LevelItem> levels)
	{
		return levels?.Where(level => !string.IsNullOrEmpty(level?.FileUid)).Take(_levelCount).ToList();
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

	private void Beep()
	{
		if (ReadyCheck.Countdown == _beeped)
		{
			return;
		}

		_beeped = ReadyCheck.Countdown;
		_services.Sounds.LastTenSeconds();
	}

	private void Begin()
	{
		MoveTo(DuelPhase.Splitting);
		_meetingLobbyId = GameStateObserver.LobbyId;
		Lobby?.Close(true);
		Lobby = null;

		foreach (DuelRival rival in _rivals)
		{
			rival.HeardAt = Time.unscaledTime;
			rival.Say(_port, new DuelMessage { Kind = DuelMessageKind.Accept });
		}

		_services.CloseMenus();
		FrogNotification.Success("The duel is on! ATH splits the lobby now", _noteSeconds);
	}

	/// <summary>
	///     No duel comes of it. Only before it is on: later the same reasons mean nothing. The host is back in the lobby with
	///     everyone else.
	/// </summary>
	private void CallOff(string why)
	{
		if (Phase is not (DuelPhase.Waiting or DuelPhase.Accepted))
		{
			return;
		}

		FrogNotification.Warn(why, _noteSeconds);

		if (Phase == DuelPhase.Accepted)
		{
			End(DuelEnd.TakenBack);
			return;
		}

		HangUp(DuelEnd.TakenBack);
		Lobby.TakeBack();
		Note = why;
		MoveTo(DuelPhase.Hosting);
	}

	/// <summary>Everyone else left before the first level, so there is nobody to hunt against.</summary>
	private void CallOffStart()
	{
		Outcome = "The duel did not start.";
		AthRequests.Stop();
		Leave(DuelEnd.Finished);
	}

	/// <summary>Both said yes already, so a duel that does not come about soon never will.</summary>
	private void CheckReached()
	{
		if (_levels.Count == 0 || Time.unscaledTime - _phaseAt < _reachSeconds)
		{
			return;
		}

		CallOff($"Could not reach {_rivals[0].Name}");
	}

	/// <summary>While the Start Window is up, it waits for everyone to be ready.</summary>
	private void CheckReady()
	{
		if (!_services.Loading.AsksToStart)
		{
			return;
		}

		// Before the countdown can begin, so the others hear of the press even when it starts the countdown.
		ShareReadiness();

		bool through = ReadyCheck.Tick(_rivals);

		Beep();
		ShareReadiness();

		if (!through)
		{
			return;
		}

		_services.Loading.Go();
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

		if (PlaysOn)
		{
			_closesAt = null;
			_run.EndAfterAttempt();
			return;
		}

		CloseNow();
	}

	/// <summary>A hunt that is over ends for good once its recap is closed.</summary>
	private void CloseOver()
	{
		if (!_run.Ctx.IsOver)
		{
			return;
		}

		_closesAt = null;

		if (_run.Ctx.AwaitsRecap)
		{
			return;
		}

		// The opponent left while the player waited for them, which held the player's own recap back.
		if (!_run.Ctx.RecapShown)
		{
			_run.ShowRecap();
			return;
		}

		if (_services.Recap.Visible)
		{
			return;
		}

		AthRequests.Stop();
	}

	private void Compare()
	{
		RunRecord theirs = Opponent.Report;
		bool waits = !Opponent.ReportIsFinal && !_skipsWait && Time.unscaledTime < _reportDueAt;

		if (_report != null && theirs != null && !waits)
		{
			_compared = true;
			// The levels only the opponent got to were never loaded here, so their pictures are missing.
			_services.DownloadAhead(_levels.Where(level => theirs.Levels?.Any(played => played.Uid == level.FileUid) == true));
			_services.DuelRecap.Show(
				new DuelRecapView(_result, _standing, WayBack(), _report, theirs)
				{
					OwnColor = PlayerManager.Instance.GetChatColor(), RivalColor = Opponent.Color,
				}
			);
			return;
		}

		if (Time.unscaledTime < _reportDueAt)
		{
			return;
		}

		Logger.LogWarning("DuelService: The opponent's hunt never came, so there is no recap of both.");
		_compared = true;
		_services.Recap.ShowPast(HistoryPage.Report(_report));
	}

	/// <summary>
	///     Says how it went. Who lost may keep the level they are on, any other hunt still on ends right away. Without anyone
	///     else left it only does unless the player says no.
	/// </summary>
	private void Decide(DuelResult result)
	{
		MoveTo(DuelPhase.Decided);
		_result = result;
		_standing = Standing() + TieBreak();
		_reportDueAt = Time.unscaledTime + _reportWaitSeconds;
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

		if (Opponent == null)
		{
			_closesAt = Time.unscaledTime + _closeSeconds;
			return;
		}

		if (result != DuelResult.Lost || !_run.KeepLevel())
		{
			_run.EndEarly();
			return;
		}

		_closesAt = Time.unscaledTime + _closeSeconds;

		// The hunt as it stands, for a winner who does not wait. The whole one follows once it is over.
		Send(new DuelMessage { Kind = DuelMessageKind.Report, Report = RunArchive.RecordOf(_run) });
	}

	private void Drop(DuelRival rival, string how)
	{
		rival.Gone = true;
		rival.HangUp(DuelEnd.Finished);
		FrogNotification.Info($"{rival.Name} {how}", _noteSeconds);

		if (Phase is not (DuelPhase.Splitting or DuelPhase.Starting) || Opponent != null)
		{
			return;
		}

		bool starting = Phase == DuelPhase.Starting;

		End(DuelEnd.Finished);

		if (!starting)
		{
			return;
		}

		AthRequests.Stop();
	}

	/// <summary><paramref name="why" /> is what the player reads, or null when they know already.</summary>
	private void DropInvite(string why)
	{
		if (Invite == null)
		{
			return;
		}

		Invite.Host.HangUp(DuelEnd.Finished);
		Invite = null;

		if (Phase == DuelPhase.Invited)
		{
			MoveTo(DuelPhase.Idle);
		}

		if (why == null)
		{
			return;
		}

		FrogNotification.Info(why, _noteSeconds);
	}

	private void DropSilent()
	{
		foreach (DuelRival rival in _rivals.Where(IsSilent).ToList())
		{
			Drop(rival, "lost the connection");
		}
	}

	private void End(DuelEnd reason)
	{
		_closesAt = null;
		Spectator.Stop();
		Lobby?.Close(false);
		Lobby = null;
		HangUp(reason);
		MoveTo(DuelPhase.Idle);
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

	/// <summary>
	///     Who came to the duel's lobby goes back there once their hunt is over and watches the host until theirs is too, unless
	///     they say no. The host stays, or there would be no lobby to come back to.
	/// </summary>
	private void GoWatch()
	{
		bool goes = IsDone && !IsOpener && !_staysAway && !Spectator.IsOn && Opponent.Score.LobbyId != null &&
		            !Opponent.Score.Over && (Phase == DuelPhase.Racing || RivalPlaysOn);

		if (!goes)
		{
			_watchesAt = null;
			return;
		}

		_watchesAt ??= Time.unscaledTime + _watchSeconds;

		if (Time.unscaledTime < _watchesAt)
		{
			return;
		}

		Spectate();
	}

	/// <summary>Ends the lines to the duel's players, and with them everything about this duel.</summary>
	private void HangUp(DuelEnd reason)
	{
		foreach (DuelRival rival in _rivals)
		{
			rival.HangUp(reason);
			_socket?.HangUp(rival.SteamId, reason);
		}

		_socket?.Rivals.Clear();
		_rivals = [];
		_levels = [];
		StartOver();
	}

	/// <summary>The player left the lobby or started a hunt with the question still open.</summary>
	private bool HasMovedOn()
	{
		return !GameStateObserver.IsInOnlineLobby || _services.SoloRun != null || _services.Loading.Visible ||
		       StateMasterCommunityHunt.IsActive || _services.Link.SetupCode != null;
	}

	/// <summary>Everyone in the player's lobby is invited to a duel by these rules.</summary>
	private void Host(RunSettings rules)
	{
		// Rerolling the first level would leave the others on another one.
		rules.Rerolls = 0;
		Rules = rules;
		Note = null;
		IsOpener = true;
		IsLobbyHidden = false;
		Lobby = new DuelLobby(
			new DuelMessage
			{
				Kind = DuelMessageKind.Invite,
				Version = MyPluginInfo.PLUGIN_VERSION,
				RuleCode = _services.Gamemodes.CodeOf(rules),
			}
		);
		_drawn = DrawAsync();
		MoveTo(DuelPhase.Hosting);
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

	/// <summary>Whether it was sent before the duel was started over. The first word on a new connection always counts.</summary>
	private bool IsOutdated(DuelMessage message)
	{
		return message != null && message.Round != _round && message.Kind is not (DuelMessageKind.Challenge
			or DuelMessageKind.Accept or DuelMessageKind.Invite or DuelMessageKind.InviteAnswer or DuelMessageKind.InviteOver);
	}

	/// <summary>
	///     The player is done with the duel, and both come back together: who hosted its lobby waits in the own one with the
	///     invitation up again, the other one goes there. Who went out to the menus stays there. When they share a lobby
	///     already after watching, its host is the next one to invite. The button under the recap goes there at once. A duel one
	///     of them walked out of leaves everyone where they are.
	/// </summary>
	private void Leave(DuelEnd reason)
	{
		bool together = ZeepkistNetwork.PlayerList?.Any(player => RivalOf(player.SteamID) != null) == true;
		string hostLobbyId = _rivals.FirstOrDefault()?.Score.LobbyId ?? _meetingLobbyId;
		float wait = _compared ? 0f : _returnSeconds;
		bool brokenOff = ReadyCheck.IsThrough && (reason == DuelEnd.GaveUp || _rivals.All(rival => rival.Gone));

		End(reason);

		if (brokenOff || !GameStateObserver.IsInOnlineLobby)
		{
			return;
		}

		if (GameStateObserver.IsLobbyHost && (together || IsOpener))
		{
			Host(Rules);
			return;
		}

		if (together || IsOpener || hostLobbyId == null || GameStateObserver.LobbyId == hostLobbyId)
		{
			return;
		}

		ReturnLobbyId = hostLobbyId;
		MoveTo(DuelPhase.Returning);
		_closesAt = Time.unscaledTime + wait;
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

	private void MoveTo(DuelPhase phase)
	{
		Logger.LogInfo($"DuelService: {Phase} -> {phase}.");
		Phase = phase;
		_phaseAt = Time.unscaledTime;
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

	/// <summary>The host picked the player, who said already that they want to play.</summary>
	private void OnChallenged(ulong from, DuelMessage challenge)
	{
		if (Phase != DuelPhase.Invited || Invite.Host.SteamId != from || !Invite.Joined)
		{
			_socket.HangUp(from, DuelEnd.Declined);
			return;
		}

		RunSettings rules = RulesOf(challenge);
		List<LevelItem> levels = Playable(challenge.Levels);

		if (rules == null || levels == null || levels.Count == 0)
		{
			Logger.LogWarning($"DuelService: {from} challenged from ATH {challenge.Version}, which does not fit this one.");
			_socket.HangUp(from, DuelEnd.OtherVersion);
			return;
		}

		DuelRival host = Invite.Host;

		Invite = null;
		IsOpener = false;
		Prepare(host, rules);
		_levels = levels;
		MoveTo(DuelPhase.Accepted);
		host.Say(_port, new DuelMessage { Kind = DuelMessageKind.Accept });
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
				CallOff(
					$"{rival.Name} has another version of ATH. You both need the same one, yours is {MyPluginInfo.PLUGIN_VERSION}"
				);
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

	private void OnInviteAnswered(ulong from, DuelGuestState state)
	{
		if (!Lobby.Take(from, state))
		{
			return;
		}

		string name = Lobby.Guests.First(guest => guest.Line.SteamId == from).Line.Name;

		_services.Sounds.Question();
		FrogNotification.Info($"{name} is ready for the duel", _noteSeconds);
	}

	/// <summary>
	///     The lobby's host invites to a duel. The invitation comes again until it is answered, and whenever its connection
	///     does.
	/// </summary>
	private void OnInvited(ulong from, DuelMessage invitation)
	{
		if (Invite?.Host.SteamId == from && Invite.RuleCode == invitation.RuleCode && !Invite.IsLeft)
		{
			Invite.Repeat();
			return;
		}

		ZeepkistNetworkPlayer player = ZeepkistNetwork.PlayerList?.FirstOrDefault(other => other.SteamID == from);

		if (player == null || GameStateObserver.IsLobbyHost)
		{
			return;
		}

		DropInvite(null);

		RunSettings rules = RulesOf(invitation);

		Invite = new DuelInvite(
			new DuelRival(from, player.GetTaggedUsername(), player.chatColor),
			GameStateObserver.LobbyId,
			invitation,
			rules == null || ProblemWith(rules) != null ? null : rules
		);
		Logger.LogInfo($"DuelService: {from} invites to a duel from ATH {invitation.Version}.");
	}

	private void OnReport(DuelRival rival, RunRecord report)
	{
		report.PlayerName = rival.Name;
		rival.Report = report;
		rival.ReportIsFinal = rival.Score.Over;
		Score.HasReports = _rivals.All(other => other.Gone || other.ReportIsFinal);
	}

	private void Play(AthSound? sound)
	{
		switch (sound)
		{
			case AthSound.RivalMedal:
				_services.Sounds.RivalMedal();
				break;
			case AthSound.RivalMatchPoint:
				_services.Sounds.RivalMatchPoint();
				break;
			case AthSound.RivalOut:
				_services.Sounds.RivalOut();
				break;
		}
	}

	private void Prepare(DuelRival rival, RunSettings rules)
	{
		Rules = rules;
		_rivals = [rival];
		_round = 0;
		_socket?.Rivals.Add(rival.SteamId);
		StartOver();
	}

	private void Race()
	{
		bool news = FollowRun();

		if (!IsOnScreen && !Score.Over)
		{
			Logger.LogInfo("DuelService: The player left the duel's hunt.");
			Outcome = ReadyCheck.IsThrough ? "You gave up the duel." : "The duel did not start.";
			FrogNotification.Info(Outcome, _noteSeconds);
			Leave(DuelEnd.GaveUp);
			return;
		}

		if (!IsOnScreen && !Spectator.IsOn)
		{
			Logger.LogInfo("DuelService: The player is done and does not wait for the opponent.");
			Outcome = $"You left the duel. {Standing()}";
			Leave(DuelEnd.Finished);
			return;
		}

		CheckReady();
		SendScore(news);
		SendReport();
		Controls.Tick();

		DropSilent();

		if (ReadyCheck.IsOpen && Opponent == null)
		{
			CallOffStart();
			return;
		}

		DuelResult result = DuelJudge.Of(
			Score,
			_rivals.Where(rival => !rival.Gone).Select(rival => rival.Score).ToList(),
			Rules.EndTargets
		);

		if (result == DuelResult.Open)
		{
			return;
		}

		Decide(result);
	}

	private void Read(DuelLetter letter)
	{
		DuelMessage message = DuelMessage.Read(letter.Text);
		DuelRival rival = RivalOf(letter.From);

		if (rival != null)
		{
			rival.HeardAt = Time.unscaledTime;
		}

		if (IsOutdated(message))
		{
			return;
		}

		switch (message?.Kind)
		{
			case DuelMessageKind.Invite:
				OnInvited(letter.From, message);
				break;
			case DuelMessageKind.InviteAnswer when Lobby != null:
				OnInviteAnswered(letter.From, message.State);
				break;
			case DuelMessageKind.InviteOver when Invite?.Host.SteamId == letter.From:
				DropInvite(
					message.Agrees ?
						$"{Invite.Host.Name} started the duel with someone else" :
						$"{Invite.Host.Name} called the duel off"
				);
				break;
			case DuelMessageKind.Challenge when rival == null:
				OnChallenged(letter.From, message);
				break;
			case DuelMessageKind.Accept or DuelMessageKind.Score when rival != null && Phase == DuelPhase.Waiting:
				Begin();
				break;
			case DuelMessageKind.Score when rival != null && message.Score != null:
				Take(rival, message.Score);
				break;
			case DuelMessageKind.Ask when rival != null && Phase == DuelPhase.Racing:
				message.Levels = Playable(message.Levels);
				Controls.OnAsked(rival, message);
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
			case DuelMessageKind.Chat when rival != null && !IsHere(rival):
				DuelChat.Show(rival.Name, rival.Color, message.Line);
				break;
			case DuelMessageKind.Report when rival != null && message.Report != null:
				OnReport(rival, message.Report);
				break;
		}
	}

	private DuelRival RivalOf(ulong steamId)
	{
		return _rivals.FirstOrDefault(rival => rival.SteamId == steamId);
	}

	/// <summary>The challenge's rules, or null when another version of ATH may mean others by them.</summary>
	private RunSettings RulesOf(DuelMessage challenge)
	{
		bool fits = DuelVersion.Fits(MyPluginInfo.PLUGIN_VERSION, challenge.Version);

		return fits ? _services.Gamemodes.ParseCode(challenge.RuleCode) : null;
	}

	/// <summary>Sends the player's whole hunt once it is over, again and again until everyone says that they have it.</summary>
	private void SendReport()
	{
		if (_report == null && _run?.Ctx.IsOver == true)
		{
			_report = RunArchive.RecordOf(_run);
		}

		if (_report == null || _rivals.All(rival => rival.Gone || rival.Score.HasReports) ||
		    Time.unscaledTime - _reportedAt < _reportSeconds)
		{
			return;
		}

		_reportedAt = Time.unscaledTime;
		Send(new DuelMessage { Kind = DuelMessageKind.Report, Report = _report });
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

	private void ShareReadiness()
	{
		if (Score.Readiness == ReadyCheck.Readiness)
		{
			return;
		}

		Score.Readiness = ReadyCheck.Readiness;
		SendScore(true);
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

	/// <summary>"You 7 - Akane 10".</summary>
	private string Standing()
	{
		return string.Join(" - ", _rivals.Select(rival => $"{rival.Name} {rival.Score.Targets}").Prepend($"You {Score.Targets}"));
	}

	/// <summary>Nothing has been played yet.</summary>
	private void StartOver()
	{
		_run = null;
		_report = null;
		_compared = false;
		_revealed = false;
		_beeped = null;
		_skipsWait = false;
		_staysAway = false;
		_watchesAt = null;
		_brokenLevels.Clear();
		Score = new DuelScore();
		Note = null;
		Controls.Reset();
		ReadyCheck.Reset();
	}

	private void StopListening()
	{
		_socket?.Shut();
		_socket = null;
	}

	private void Take(DuelRival rival, DuelScore score)
	{
		string news = ShowsScores ? DuelNews.Of(rival.Name, rival.Score, score) : null;
		AthSound? sound = ShowsScores ? DuelNews.SoundOf(rival.Score, score, Rules.EndTargets) : null;

		rival.Score = score;
		Play(sound);

		if (news == null)
		{
			return;
		}

		FrogNotification.Info(news, _noteSeconds);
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

	private void Tick()
	{
		if (Time.unscaledTime < _tickAt || !SteamClient.IsValid)
		{
			return;
		}

		_tickAt = Time.unscaledTime + _tickSeconds;

		if (!GameStateObserver.IsInOnlineLobby && Phase == DuelPhase.Idle)
		{
			DropInvite(null);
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

	/// <summary>The recap of both comes up once every hunt is here. The duel is over when it is closed.</summary>
	private void TickComparison()
	{
		if (!IsRevealed)
		{
			return;
		}

		if (RivalPlaysOn)
		{
			_reportDueAt = Time.unscaledTime + _reportWaitSeconds;
			return;
		}

		if (!_compared)
		{
			Compare();
			return;
		}

		if (_services.DuelRecap.Visible || _services.Recap.Visible)
		{
			return;
		}

		LeaveWait();
	}

	private void TickDecided()
	{
		DropSilent();

		if (HoldsRecap)
		{
			TickComparison();
			return;
		}

		CloseDecided();
		CloseInTime();
	}

	/// <summary>Whether the invited player can look at the invitation, and whether it still stands.</summary>
	private void TickInvite()
	{
		if (Invite.IsLeft)
		{
			DropInvite(null);
			return;
		}

		if (Invite.HasLostHost)
		{
			DropInvite($"{Invite.Host.Name} no longer hosts this lobby, so there is no duel");
			return;
		}

		bool busy = Phase is not (DuelPhase.Idle or DuelPhase.Invited) || HasMovedOn();

		Invite.Tick(_port, busy);

		if (busy && Phase == DuelPhase.Invited)
		{
			MoveTo(DuelPhase.Idle);
			return;
		}

		if (busy || Phase == DuelPhase.Invited)
		{
			return;
		}

		IsLobbyHidden = false;
		MoveTo(DuelPhase.Invited);
		_services.Sounds.Question();
	}

	private void TickPhase()
	{
		Spectator.Tick();

		if (Invite != null)
		{
			TickInvite();
		}

		switch (Phase)
		{
			case DuelPhase.Hosting or DuelPhase.Waiting when HasMovedOn() || !GameStateObserver.IsLobbyHost:
				End(DuelEnd.Busy);
				break;
			case DuelPhase.Hosting:
				Lobby.Tick(_port);
				break;
			case DuelPhase.Waiting:
				Lobby.Tick(_port);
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
				GoWatch();
				break;
			case DuelPhase.Decided:
				SendScore(FollowRun());
				SendReport();
				TickDecided();
				GoWatch();
				break;
			case DuelPhase.Returning when HasMovedOn():
				End(DuelEnd.Finished);
				break;
			case DuelPhase.Returning:
				CloseInTime();
				break;
		}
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

	/// <summary>" - you took the last medal 4.1 s sooner", when that decided it.</summary>
	private string TieBreak()
	{
		if (_result == DuelResult.Draw || Opponent == null || Opponent.Score.Targets != Score.Targets)
		{
			return "";
		}

		string winner = _result == DuelResult.Won ? "you" : Opponent.Name;
		double seconds = Math.Abs(Opponent.Score.LastTargetMs - Score.LastTargetMs) / 1000d;

		return $" - {winner} took the last medal {seconds.ToString("0.0", CultureInfo.InvariantCulture)} s sooner";
	}

	/// <summary>Where both meet again, for the button under the recap: the lobby of who hosted the duel.</summary>
	private string WayBack()
	{
		return IsOpener ? "Back to Duel Lobby" : $"Back to {Opponent.Name}'s Lobby";
	}
}
