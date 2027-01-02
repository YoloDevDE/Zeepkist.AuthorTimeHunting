using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Ranking;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;
using ZeepSDK.Level;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     Every animation the Animation Test can play, each from its start and with its sound. One plays at a time, on a
///     made-up hunt: nothing is sent to anyone and nothing is saved.
/// </summary>
public class AnimationDeck
{
	private const string _opponent = SampleDuel.Opponent;

	private const float _noteSeconds = 5f;

	/// <summary>Short enough for the Screenshot Tour that a note is gone before the next picture.</summary>
	private const float _shortNoteSeconds = 1.8f;

	private const int _votesNeeded = 3;

	/// <summary>The card the opponent throws, and the one thrown at them.</summary>
	private const string _thrownCard = "gremlin";

	/// <summary>How long the tutorial's light stays on each part of the HUD, one swell of it.</summary>
	private const float _lightSeconds = 2f;

	/// <summary>How long the cards stay up once one is picked, which a hunt fills with the next level's download.</summary>
	private const int _pickedMilliseconds = 1500;

	/// <summary>How long the start lights take until they are green.</summary>
	private const float _startSeconds = 1.9f;

	/// <summary>How long a tier of trophies takes until its last card is on, and the two the cards wait for.</summary>
	private const float _tierSeconds = 2.6f;

	private const float _legendarySeconds = 4f;

	private const float _mythicSeconds = HudSounds.MythicClimaxSeconds + _tierSeconds;

	/// <summary>How long a recap with a Common and a Rare tier takes to get to its page.</summary>
	private const float _twoTierSeconds = 9.5f;

	/// <summary>How long a Level Summary takes to count its medal and its time in.</summary>
	private const float _summarySeconds = 4f;

	private static readonly HudSpot[] _spots =
	[
		HudSpot.Timer, HudSpot.LevelCard, HudSpot.Target, HudSpot.Score, HudSpot.Skip, HudSpot.Broken,
	];

	private readonly ModServices _services;

	/// <summary>Whether the loading picture or the cover over a wrong level is up.</summary>
	private bool _covered;

	/// <summary>When the tutorial's light came on, or null while it is off.</summary>
	private float? _litAt;

	public AnimationDeck(ModServices services)
	{
		_services = services;
		StartLights = new AnimationEntry(
			AnimationGroup.HuntBar,
			UiIcon.Stopwatch,
			"Start Lights",
			() => Sample.SimulateStartLights(),
			_startSeconds
		);
		Entries =
		[
			.. HuntBar(), .. Messages(), .. LevelEnds(), .. Finishes(), .. CardPicks(), .. Recaps(), .. Multiplayer(),
			.. DuelWindows(), .. DuelEvents(), .. Others(),
		];
	}

	public IReadOnlyList<AnimationEntry> Entries { get; }

	/// <summary>The one animation that needs a soapbox on the start.</summary>
	public AnimationEntry StartLights { get; }

	/// <summary>What was played last, or null before the first.</summary>
	public AnimationEntry Last { get; private set; }

	/// <summary>Whether a new animation leaves the others on, to see them side by side.</summary>
	public bool Together { get; set; }

	/// <summary>Whether the made-up Team Panel is up.</summary>
	public bool ShowsTeamPanel { get; private set; }

	/// <summary>The made-up duel on the Duel Progress.</summary>
	public SampleDuel Duel { get; } = new();

	/// <summary>Whether the made-up Duel Progress is up.</summary>
	public bool ShowsDuelProgress { get; private set; }

	/// <summary>Whether what plays covers the screen, so the buttons have to make room.</summary>
	public bool CoversScreen =>
		_covered || _services.Recap.Visible || _services.LevelSummary.Visible || _services.CardPick.Visible ||
		_services.ResumePrompt.Visible || _services.Overhaul.Visible || _services.DuelWait.Visible ||
		_services.DuelRecap.Visible || _services.DuelLobby.Visible;

	private static float NoteSeconds => Developer.Photographing ? _shortNoteSeconds : _noteSeconds;

	private AdjustUiRun Sample => _services.AdjustUi.Sample;

	/// <summary>
	///     Plays <paramref name="entry" /> from its start, in place of whatever plays unless they play <see cref="Together" />. The
	///     duel's events follow each other on the same Duel Progress.
	/// </summary>
	public void Play(AnimationEntry entry)
	{
		if (!Together && (entry.Group != AnimationGroup.Duel || Last?.Group != AnimationGroup.Duel))
		{
			Stop();
		}

		Last = entry;
		entry.Play();
	}

	/// <summary>Takes everything down, so the HUD is back to a hunt nothing happens in.</summary>
	public void Stop()
	{
		Simulate(HudSimulation.None);
		RunMessage.Clear();
		VoteMessage.Clear();
		_services.Recap.Hide();
		_services.LevelSummary.Hide();
		_services.CardPick.Hide();
		_services.ResumePrompt.Hide();
		_services.DuelPanel.Preview = null;
		_services.FinishPanel.Preview = null;
		_services.DuelWait.Preview = null;
		_services.DuelLobby.Preview = null;
		_services.DuelRecap.Hide();
		SampleChat.HideServerMessage();
		ShowsTeamPanel = false;
		ShowsDuelProgress = false;
		Duel.Reset();
		_litAt = null;
		Uncover();

		if (!_services.Overhaul.Visible)
		{
			return;
		}

		_services.Overhaul.Close();
	}

	/// <summary>Moves the tutorial's light and the duel's clocks on. A click or Escape takes a cover down, as no level loads behind it.</summary>
	public void Tick()
	{
		Shine();
		Duel.Tick();

		if (!_covered || (!Input.GetMouseButtonDown(0) && !Input.GetKeyDown(KeyCode.Escape)))
		{
			return;
		}

		Stop();
	}

	private static AnimationEntry Message(UiIcon icon, string text, Color32 colour, Action sound)
	{
		return new AnimationEntry(
			AnimationGroup.HuntBar,
			icon,
			text,
			() =>
			{
				RunMessage.Show(text, colour);
				sound();
			}
		);
	}

	private static float SecondsOf(TrophyTier tier)
	{
		return tier switch
		{
			TrophyTier.Legendary => _legendarySeconds,
			TrophyTier.Mythic => _mythicSeconds,
			_ => _tierSeconds,
		};
	}

	private static void TakeGold(Level level)
	{
		level.PersonalBestTime = (float)((level.AuthorTime + level.GoldTime) * 0.5d);
		level.Skipped = true;
	}

	private static void Tell(string news)
	{
		if (news == null)
		{
			return;
		}

		FrogNotification.Info(news, NoteSeconds);
	}

	/// <summary>Your own name on the made-up Team Panel, as if you had just sniped the medal.</summary>
	private void BlinkName()
	{
		ShowsTeamPanel = true;

		if (ZeepkistNetwork.LocalPlayer == null)
		{
			return;
		}

		_services.Snipes.Flash(ZeepkistNetwork.LocalPlayer.SteamID);
	}

	private IEnumerable<AnimationEntry> CardPicks()
	{
		return
		[
			new AnimationEntry(
				AnimationGroup.Cards,
				UiIcon.Layers,
				"Good Cards",
				() => PickCard(true, "2 OF 3 LEVELS TAKEN", "Pick a card to help you", DealAlone(true))
			),
			new AnimationEntry(
				AnimationGroup.Cards,
				UiIcon.LayersFull,
				"Bad Cards",
				() => PickCard(false, "1 OF 3 LEVELS TAKEN", "Pick the card that hurts least", DealAlone(false))
			),
			new AnimationEntry(
				AnimationGroup.Cards,
				UiIcon.People,
				"Duel Cards",
				() => PickCard(true, "LEVEL TAKEN", "Pick a card to throw at your opponent", DealThrown())
			),
		];
	}

	private void CatchCard()
	{
		HuntCard card = HuntCards.Of(_thrownCard);

		Duel.Own(score => SampleDuel.Catch(score, card));
		_services.Sounds.Stamp();
		FrogNotification.Error($"{_opponent} throws {card.Name} at you! {card.Span(card.Levels)}", NoteSeconds);
	}

	private void CountVote(int cast)
	{
		VoteMessage.Count(cast, _votesNeeded);
		_services.Sounds.VoteCast();
	}

	private List<HuntCard> DealAlone(bool good)
	{
		return HuntCards.Deal(good, RulesOf("roguelike"), new CardHand(), 1);
	}

	private List<HuntCard> DealThrown()
	{
		DuelRival rival = new(0UL, _opponent, SampleDuel.OpponentColor) { Score = new DuelScore { Targets = 1, Lives = 3 } };

		return DuelCards.Deal(true, new AthCtx(DuelRules()), [rival]);
	}

	private AnimationEntry DuelEvent(UiIcon icon, string label, Action happen)
	{
		return new AnimationEntry(
			AnimationGroup.Duel,
			icon,
			label,
			() =>
			{
				ShowsDuelProgress = true;
				happen();
			}
		);
	}

	/// <summary>What can happen in a duel, on a Duel Progress that stays up.</summary>
	private IEnumerable<AnimationEntry> DuelEvents()
	{
		return
		[
			DuelEvent(UiIcon.Repeat, "Start Over", Duel.Reset),
			DuelEvent(UiIcon.Trophy, "You Take a Level", () => Duel.Own(SampleDuel.TakeLevel)),
			DuelEvent(UiIcon.Flag, "Your Next Level", () => Duel.Own(SampleDuel.NextLevel)),
			DuelEvent(UiIcon.Heartbreak, "You Lose a Life", () => Duel.Own(SampleDuel.LoseLife)),
			RivalEvent(UiIcon.Award, "Opponent Takes It", SampleDuel.TakeLevel),
			RivalEvent(UiIcon.Rocket, "Opponent: Next Level", SampleDuel.NextLevel),
			RivalEvent(UiIcon.Repeat, "Opponent: New Attempt", SampleDuel.StartAttempt),
			RivalEvent(UiIcon.Stopwatch, "Opponent: Best Time", SampleDuel.FinishFaster),
			RivalEvent(UiIcon.Hourglass, "Opponent Gains Time", SampleDuel.GainTime),
			RivalEvent(UiIcon.Heartbreak, "Opponent Loses a Life", SampleDuel.LoseLife),
			RivalEvent(UiIcon.Award, "Opponent: Gold Skip", score => SampleDuel.Skip(score, SkipKind.Gold)),
			RivalEvent(UiIcon.Skip, "Opponent: Free Skip", score => SampleDuel.Skip(score, SkipKind.FreeSkip)),
			RivalEvent(UiIcon.Warning, "Opponent: Broken", score => SampleDuel.Skip(score, SkipKind.Broken)),
			RivalEvent(UiIcon.Pause, "Opponent Pauses", score => score.Activity = DuelActivity.Paused),
			RivalEvent(UiIcon.Gear, "Opponent in a Menu", score => score.Activity = DuelActivity.InMenu),
			DuelEvent(UiIcon.Layers, "Opponent Throws a Card", CatchCard),
			DuelEvent(UiIcon.PaperPlane, "You Throw a Card", ThrowCard),
			DuelEvent(UiIcon.Exit, "Opponent Leaves", Duel.Leave),
		];
	}

	private RunSettings DuelRules()
	{
		return RulesOf("roguelike-duel");
	}

	private AnimationEntry DuelWindow(UiIcon icon, string label, Func<DuelView> view)
	{
		return new AnimationEntry(
			AnimationGroup.Multiplayer,
			icon,
			label,
			() =>
			{
				DuelView preview = view();

				preview.Rival = _opponent;
				_services.DuelPanel.Preview = preview;
				_services.Sounds.Question();
			}
		);
	}

	/// <summary>The window around a duel in each of its states. Its buttons only close it.</summary>
	private IEnumerable<AnimationEntry> DuelWindows()
	{
		return
		[
			new AnimationEntry(
				AnimationGroup.Multiplayer,
				UiIcon.People,
				"Duel Lobby (Host)",
				() => _services.DuelLobby.Preview = SampleDuel.HostLobby(TestDuelRules())
			),
			new AnimationEntry(
				AnimationGroup.Multiplayer,
				UiIcon.Lightning,
				"Duel Lobby (Guest)",
				() => _services.DuelLobby.Preview = SampleDuel.GuestLobby(TestDuelRules())
			),
			DuelWindow(
				UiIcon.Hourglass,
				"Duel Lobby Closed",
				() =>
					new DuelView
					{
						Phase = DuelPhase.Hosting,
						IsLobbyHidden = true,
						LobbyStatus = "Pick your opponent, 1 player is ready.",
					}
			),
			DuelWindow(
				UiIcon.Info,
				"Duel Request",
				() => new DuelView { Vote = new DuelVote(DuelAsk.Pause, false), VoteLeft = 25 }
			),
			DuelWindow(
				UiIcon.PaperPlane,
				"Your Request",
				() => new DuelView { Vote = new DuelVote(DuelAsk.End, true), VoteLeft = 30 }
			),
			DuelWindow(UiIcon.Coffee, "Duel Pause", () => new DuelView { IsPausing = true, PauseLeft = 120 }),
			DuelWindow(
				UiIcon.Heartbreak,
				"Duel Lost",
				() =>
					new DuelView
					{
						Phase = DuelPhase.Decided,
						Outcome = $"You lost the duel. You 4 - {_opponent} 5",
						PlaysOn = true,
						ClosesIn = 30,
					}
			),
			DuelWindow(
				UiIcon.Trophy,
				"Duel Over",
				() =>
					new DuelView
					{
						Phase = DuelPhase.Decided, Outcome = $"You won the duel! You 5 - {_opponent} 3", ClosesIn = 30,
					}
			),
			DuelWindow(
				UiIcon.Exit,
				"Duel Way Back",
				() =>
					new DuelView
					{
						Phase = DuelPhase.Returning, Outcome = $"You lost the duel. You 3 - {_opponent} 5", ClosesIn = 10,
					}
			),
			new AnimationEntry(
				AnimationGroup.Multiplayer,
				UiIcon.Eye,
				"Waiting for Opponent",
				() => _services.DuelWait.Preview = Duel.Wait()
			),
			new AnimationEntry(
				AnimationGroup.Multiplayer,
				UiIcon.Back,
				"Duel, Going Back",
				() => _services.DuelWait.Preview = Duel.GoingBack()
			),
			new AnimationEntry(
				AnimationGroup.Multiplayer,
				UiIcon.People,
				"Duel Recap",
				() => _services.DuelRecap.Show(SampleDuel.Recap())
			),
		];
	}

	private AnimationEntry Finish(UiIcon icon, string label, Func<FinishView> sample)
	{
		return new AnimationEntry(AnimationGroup.Finish, icon, label, () => _services.FinishPanel.Preview = sample());
	}

	/// <summary>The finish panel for what an attempt can bring, in the format of the settings.</summary>
	private IEnumerable<AnimationEntry> Finishes()
	{
		return
		[
			Finish(UiIcon.Cross, "No Medal", SampleFinish.NoMedal), Finish(UiIcon.Award, "Gold Unlocked", SampleFinish.Gold),
			Finish(UiIcon.Trophy, "Author Unlocked", SampleFinish.Author),
			Finish(UiIcon.Warning, "Checkpoints Missed", SampleFinish.MissedCheckpoints),
		];
	}

	private IEnumerable<AnimationEntry> HuntBar()
	{
		return
		[
			StartLights, Simulation(AnimationGroup.HuntBar, UiIcon.Flag, "Half Time", HudSimulation.HalfTime),
			Simulation(AnimationGroup.HuntBar, UiIcon.Hourglass, "Low Time", HudSimulation.LowTime),
			Simulation(AnimationGroup.HuntBar, UiIcon.Warning, "Skip Ends Hunt", HudSimulation.SkipEndsRun),
			Simulation(AnimationGroup.HuntBar, UiIcon.Stopwatch, "Last Minute", HudSimulation.LastMinute),
			Simulation(AnimationGroup.HuntBar, UiIcon.Alarm, "Last 10 Seconds", HudSimulation.LastTenSeconds),
			Simulation(AnimationGroup.HuntBar, UiIcon.Fire, "Overtime", HudSimulation.Overtime),
			Simulation(AnimationGroup.HuntBar, UiIcon.Pause, "Pause", HudSimulation.Break),
		];
	}

	private IEnumerable<AnimationEntry> LevelEnds()
	{
		return
		[
			Simulation(AnimationGroup.Level, UiIcon.Award, "Gold Taken", HudSimulation.GoldTaken),
			Simulation(AnimationGroup.Level, UiIcon.Trophy, "Author Taken", HudSimulation.AuthorTaken),
			new AnimationEntry(AnimationGroup.Level, UiIcon.Bars, "Live Ranking Moves", LiveRankingMedals.Replay),
			new AnimationEntry(
				AnimationGroup.Level,
				UiIcon.Sparkles,
				"Live Ranking New Medal",
				LiveRankingMedals.PreviewNewMedal
			),
			Summary(UiIcon.Check, "Success Stamp", level => level.PersonalBestTime = (float)(level.AuthorTime * 0.99d)),
			Summary(UiIcon.Award, "Consolation Stamp", TakeGold),
			Summary(UiIcon.Skip, "Free Skip Stamp", level => level.FreeSkipped = true),
			Summary(UiIcon.Skull, "Failed Stamp", level => level.Skipped = true),
			Summary(UiIcon.Hammer, "Broken Stamp", level => level.MarkBroken("Marked by user")),
			Summary(UiIcon.Cone, "Autobroken Stamp", level => level.WriteOff("Gold is faster than the author time")),
		];
	}

	/// <summary>The recap of a made-up lobby after a hunt by these rules, over the levels of the last hunt.</summary>
	private AnimationEntry LobbyRecap(UiIcon icon, string label, RunSettings rules)
	{
		return new AnimationEntry(
			AnimationGroup.Multiplayer,
			icon,
			label,
			() =>
			{
				RunReportView own = SampleRecap.Of(TrophyTier.Common, TrophyTier.Rare);

				_services.Recap.Show(null, own, true, SampleLobby.Recap(own, rules));
			},
			_twoTierSeconds
		);
	}

	private AnimationEntry LobbySummary(UiIcon icon, string label, Action<Level> end)
	{
		return new AnimationEntry(
			AnimationGroup.Multiplayer,
			icon,
			label,
			() => ShowSummary(level =>
				{
					end(level);
					Sample.Lobby = SampleLobby.Of(level, RulesOf("free4all"));
				}
			),
			_summarySeconds
		);
	}

	/// <summary>What a hunt says in the drawer under the clock, each with the sound that goes with it.</summary>
	private IEnumerable<AnimationEntry> Messages()
	{
		return
		[
			Message(UiIcon.Skip, "Free Skip", Color.Style.Skip.Free, () => _services.Sounds.FreeSkip()),
			Message(UiIcon.Award, "Consolation Skip", Color.Zeepkist.Medal.Gold, () => _services.Sounds.FreeSkip()),
			Message(UiIcon.Skull, "Penalty Skip", Color.Style.Skip.Penalty, () => _services.Sounds.PenaltySkip()),
			Message(UiIcon.Heartbreak, "1 Life Left", Color.Style.Status.Bad, () => _services.Sounds.PenaltySkip()),
			Message(UiIcon.Heart, "No Lives Left", Color.Style.Status.Alert, () => _services.Sounds.CriticalSkip()), Message(
				UiIcon.Hammer,
				"Broken Skip",
				Color.Style.Skip.Broken,
				() =>
				{
				}
			),
			Message(
				UiIcon.Cross,
				"Level Lost",
				Color.Style.Status.Bad,
				() =>
				{
				}
			),
			new AnimationEntry(
				AnimationGroup.HuntBar,
				UiIcon.Slow,
				"1 Minute Left",
				() =>
				{
					_services.Sounds.ClockLow();
					RunMessage.LevelTimeLow();
				}
			),
			new AnimationEntry(
				AnimationGroup.HuntBar,
				UiIcon.Bullseye,
				"Last Attempt",
				() =>
				{
					_services.Sounds.Overtime();
					RunMessage.LastAttempt();
				}
			),
			new AnimationEntry(AnimationGroup.HuntBar, UiIcon.Fire, "Overtime Starts", RunMessage.LastChance),
			new AnimationEntry(AnimationGroup.HuntBar, UiIcon.Cross, "No Overtime", RunMessage.TooLate),
		];
	}

	private IEnumerable<AnimationEntry> Multiplayer()
	{
		return
		[
			new AnimationEntry(AnimationGroup.Multiplayer, UiIcon.People, "Team Panel", () => ShowsTeamPanel = true),
			new AnimationEntry(AnimationGroup.Multiplayer, UiIcon.Info, "Server Message", SampleChat.ShowServerMessage),
			new AnimationEntry(AnimationGroup.Multiplayer, UiIcon.PaperPlane, "Chat", SampleChat.WriteChat),
			Simulation(AnimationGroup.Multiplayer, UiIcon.Thief, "Snipe Countdown", HudSimulation.Snipe),
			new AnimationEntry(AnimationGroup.Multiplayer, UiIcon.Skip, "Vote Skip 1/3", () => CountVote(1)),
			new AnimationEntry(AnimationGroup.Multiplayer, UiIcon.Skip, "Vote Skip 2/3", () => CountVote(2)), new AnimationEntry(
				AnimationGroup.Multiplayer,
				UiIcon.Check,
				"Vote Skip Passed",
				() =>
				{
					VoteMessage.Passed();
					_services.Sounds.VotePassed();
				}
			),
			new AnimationEntry(
				AnimationGroup.Multiplayer,
				UiIcon.Award,
				"First Medal",
				() =>
				{
					RunMessage.ShowNamed(_opponent, SampleDuel.OpponentColor, "got the AT", Color.Style.Status.Alert);
					_services.Sounds.SnipeStart();
				}
			),
			new AnimationEntry(AnimationGroup.Multiplayer, UiIcon.Thief, "Sniper Blinks", BlinkName),
			LobbySummary(UiIcon.Trophy, "Lobby Summary", level => level.PersonalBestTime = (float)(level.AuthorTime * 0.995d)),
			LobbySummary(UiIcon.Hammer, "Lobby Summary, Broken", level => level.MarkBroken("Marked by host")),
			LobbyRecap(UiIcon.People, "Lobby Recap", RulesOf("community")),
			LobbyRecap(UiIcon.Flag, "Lobby Recap, Free4All", RulesOf("free4all")),
			LobbyRecap(UiIcon.Shield, "Lobby Recap, Teams", new RunSettings { Multiplayer = true, Teams = 2 }),
		];
	}

	private IEnumerable<AnimationEntry> Others()
	{
		return
		[
			new AnimationEntry(
				AnimationGroup.Other,
				UiIcon.Rocket,
				"Loading Picture",
				() =>
				{
					_covered = true;
					_services.Loading.Show("Getting your lobby ready...");
				}
			),
			new AnimationEntry(
				AnimationGroup.Other,
				UiIcon.Restart,
				"Wrong Level",
				() =>
				{
					_covered = true;
					_services.Recovery.Show("Your Level", 2);
				}
			),
			new AnimationEntry(
				AnimationGroup.Other,
				UiIcon.History,
				"Unfinished Hunt",
				() => _services.ResumePrompt.Preview(Unfinished())
			),
			new AnimationEntry(AnimationGroup.Other, UiIcon.Eye, "Tutorial Light", () => _litAt = Time.unscaledTime),
			new AnimationEntry(AnimationGroup.Other, UiIcon.Balloon, "3.0 Welcome", () => _services.Overhaul.Preview()),
		];
	}

	private async void PickCard(bool good, string title, string question, List<HuntCard> dealt)
	{
		HuntCard picked = await _services.CardPick.PickAsync(good, title, question, dealt, new CardHand(), 1);

		if (picked == null)
		{
			return;
		}

		await Task.Delay(_pickedMilliseconds);
		_services.CardPick.Hide();
	}

	private AnimationEntry RecapOf(UiIcon icon, string label, params TrophyTier[] tiers)
	{
		return new AnimationEntry(
			AnimationGroup.Recap,
			icon,
			label,
			() => _services.Recap.Show(null, SampleRecap.Of(tiers), true),
			SecondsOf(tiers.FirstOrDefault())
		);
	}

	private IEnumerable<AnimationEntry> Recaps()
	{
		return
		[
			RecapOf(
				UiIcon.Trophy,
				"Full Recap",
				TrophyTier.Common,
				TrophyTier.Uncommon,
				TrophyTier.Rare,
				TrophyTier.Epic,
				TrophyTier.Legendary,
				TrophyTier.Mythic
			),
			RecapOf(UiIcon.Flag, "Without Trophies"),
			new AnimationEntry(
				AnimationGroup.Recap,
				UiIcon.Bars,
				"Recap Page",
				() =>
					_services.Recap.Show(
						null,
						SampleRecap.Of(TrophyTier.Common, TrophyTier.Rare, TrophyTier.Legendary),
						false
					)
			),
			new AnimationEntry(
				AnimationGroup.Recap,
				UiIcon.LayersFull,
				"Roguelike Recap",
				() => _services.Recap.Show(null, SampleRecap.WithCards(), true),
				_twoTierSeconds
			),
			RecapOf(UiIcon.Star, "Common", TrophyTier.Common), RecapOf(UiIcon.Star, "Uncommon", TrophyTier.Uncommon),
			RecapOf(UiIcon.Star, "Rare", TrophyTier.Rare), RecapOf(UiIcon.Gem, "Epic", TrophyTier.Epic),
			RecapOf(UiIcon.Fire, "Legendary", TrophyTier.Legendary), RecapOf(UiIcon.Sparkles, "Mythic", TrophyTier.Mythic),
		];
	}

	private AnimationEntry RivalEvent(UiIcon icon, string label, Action<DuelScore> change)
	{
		return DuelEvent(icon, label, () => Tell(Duel.Rival(change)));
	}

	private RunSettings RulesOf(string gamemode)
	{
		return _services.Gamemodes.Resolve(gamemode).CreateSettings();
	}

	/// <summary>The tutorial's light on one part of the HUD after the other.</summary>
	private void Shine()
	{
		if (_litAt == null)
		{
			return;
		}

		int spot = (int)((Time.unscaledTime - _litAt.Value) / _lightSeconds);

		if (spot >= _spots.Length)
		{
			_litAt = null;
			return;
		}

		UiSpotlight.Shine(_spots[spot], Color.Zeepkist.Medal.Gold);
	}

	/// <summary>The Level Summary of the level being driven, had it just ended the way <paramref name="end" /> says.</summary>
	private void ShowSummary(Action<Level> end)
	{
		LevelScriptableObject loaded = LevelApi.CurrentLevel;

		if (loaded == null)
		{
			return;
		}

		AdjustUiRun sample = Sample;
		Level driven = sample.Ctx.CurrentLevel;
		Level ended = new(loaded);

		end(ended);
		sample.Ctx.CurrentLevel = ended;
		_services.LevelSummary.Show(sample);
		sample.Ctx.CurrentLevel = driven;
		sample.Lobby = null;
	}

	private void Simulate(HudSimulation simulation)
	{
		Sample.Simulate(simulation, _services.Sounds);
		RunHudView.Clear();
	}

	private AnimationEntry Simulation(AnimationGroup group, UiIcon icon, string label, HudSimulation simulation)
	{
		return new AnimationEntry(group, icon, label, () => Simulate(AdjustUiRun.With(Sample.Simulated, simulation)));
	}

	private AnimationEntry Summary(UiIcon icon, string label, Action<Level> end)
	{
		return new AnimationEntry(AnimationGroup.Level, icon, label, () => ShowSummary(end), _summarySeconds);
	}

	private RunSettings TestDuelRules()
	{
		return RulesOf("duel");
	}

	private void ThrowCard()
	{
		HuntCard card = HuntCards.Of(_thrownCard);

		Duel.Rival(score => SampleDuel.Catch(score, card));
		FrogNotification.Success($"You threw {card.Name}", NoteSeconds);
	}

	private void Uncover()
	{
		if (!_covered)
		{
			return;
		}

		_covered = false;
		_services.Loading.Hide();
		_services.Recovery.Hide();
	}

	private RunSnapshot Unfinished()
	{
		Gamemode gamemode = _services.Gamemodes.ForRun();
		RunSettings rules = gamemode.CreateSettings();

		return new RunSnapshot
		{
			SavedAt = DateTime.UtcNow,
			GamemodeId = gamemode.Id,
			Settings = rules,
			FreeSkips = rules.FreeSkips,
			LivesLeft = rules.LifeCount,
			ClockMs = Sample.ClockMs,
			TargetMedals = 5,
		};
	}
}
