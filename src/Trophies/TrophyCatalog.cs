using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Trophies;

/// <summary>
///     Every trophy there is, in the order a recap hands them out, each with its tier and how to earn it, and the
///     run's stats after them. A playlist earns only those that picking easy levels does not make easier.
/// </summary>
public static class TrophyCatalog
{
	public static readonly TrophyKind FlawlessRun =
		new(
			"FLAWLESS HUNT",
			TrophyTier.Mythic,
			UiIcon.Trophy,
			"Take every level of a hunt, **25** or more, without a single skip\n-# Broken levels aside",
			false
		) { Place = TrophyPlace.Singleplayer, MinimumTarget = HuntMedal.Author, Targets = 25 };

	public static readonly TrophyKind Yahtzee = new(
		"YAHTZEE",
		TrophyTier.Mythic,
		UiIcon.Dice,
		"**5** levels in a row with a **world record**, an **Apex**, an **Expert**, an **Author** and a **Gold**\n-# In any order",
		false
	) { Levels = 5, Needs = HasRecords };

	public static readonly TrophyKind BountyHunter = new(
		"BOUNTY HUNTER",
		TrophyTier.Mythic,
		UiIcon.Thief,
		"Take **4** **world records|world record** or more from the same player in one hunt",
		false
	) { Targets = 4, Needs = HasRecords };

	public static readonly TrophyKind AbsoluteOiia =
		new(
			"ABSOLUTE OIIA",
			TrophyTier.Mythic,
			UiIcon.Tornado,
			"# SPIN SPIN SPIN SPIN SPIN\nSpin fast for **60s|time** in one hunt\n-# In the air or on the ground",
			true
		)
		{
			Art = new AthImage("AuthorTimeHunting.AbsoluteOiia.jpg"),
			SmallArt = new AthImage("AuthorTimeHunting.AbsoluteOiiaSmall.png"),
		};

	public static readonly TrophyKind Riolu = new(
		"RIOLU",
		TrophyTier.Mythic,
		UiIcon.Slow,
		"Beat a **world record** without ever going faster than **20 km/h|speed**\n-# On a level that takes over **10s|time**",
		false
	) { Needs = HasRecords };

	public static readonly TrophyKind DejaVu =
		new(
			"DEJA VU",
			TrophyTier.Mythic,
			UiIcon.Repeat,
			"Match your best time of the hunt on a level to the **0.001s|time**\n-# **20s|time** or longer, and not one that drives itself",
			false
		) { CountsOnPlaylists = true, Needs = settings => HasAttempts(settings, 2) };

	public static readonly TrophyKind JackOfAllTradesTwo = new(
		"JACK OF ALL TRADES II",
		TrophyTier.Mythic,
		UiIcon.LayersFull,
		"Drive on every surface in one hunt\n-# Each kind of ice on its own",
		false
	);

	public static readonly TrophyKind NewBest = new(
		"NEW PB",
		TrophyTier.Legendary,
		UiIcon.Award,
		"Take more targets than ever before under the same rules",
		false
	);

	public static readonly TrophyKind StreakFive =
		new("HOT STREAK V", TrophyTier.Legendary, UiIcon.Lightning, "Take **25** targets in a row", false)
		{
			MinimumTarget = HuntMedal.Author, Targets = 25,
		};

	public static readonly TrophyKind CheckpointCounterFive = new(
		"CHECKPOINT COUNTER V",
		TrophyTier.Legendary,
		UiIcon.Flag,
		"Finish a level with **50** checkpoints or more",
		false
	);

	public static readonly TrophyKind SightreadFive = new(
		"SIGHTREAD V",
		TrophyTier.Legendary,
		UiIcon.Eye,
		"Finish a level you have no record on with your first attempt\n-# **Author time|author** of **1:30|time** or more",
		false
	);

	public static readonly TrophyKind JackOfAllTrades = new(
		"JACK OF ALL TRADES",
		TrophyTier.Legendary,
		UiIcon.Layers,
		"Drive on every surface in one hunt\n-# Tarmac, grass, sand, soap, wood, mud and ice",
		false
	);

	public static readonly TrophyKind Kleptomancy = new(
		"KLEPTOMANCY",
		TrophyTier.Legendary,
		UiIcon.Star,
		"Steal **5** **world records|world record** or more in one hunt\n-# Each from a different player",
		false
	) { Targets = 5, Needs = HasRecords };

	public static readonly TrophyKind BigThree = new(
		"THE BIG 3",
		TrophyTier.Mythic,
		UiIcon.Three,
		"Beat **Kernkob**, **justMaki** and **ZOMAN** on a level all three have a time on",
		false
	) { CountsOnPlaylists = true, Needs = HasRecords };

	public static readonly TrophyKind Purist =
		new(
			"PURIST",
			TrophyTier.Legendary,
			UiIcon.Shield,
			"Take **15** targets or more and never skip or write a level off\n-# Autobroken levels aside",
			false
		) { Place = TrophyPlace.Singleplayer, MinimumTarget = HuntMedal.Author, Targets = 15 };

	public static readonly TrophyKind StreakFour =
		new("HOT STREAK IV", TrophyTier.Epic, UiIcon.Lightning, "Take **15** targets in a row", false)
		{
			MinimumTarget = HuntMedal.Author, Targets = 15,
		};

	public static readonly TrophyKind CheckpointCounterFour = new(
		"CHECKPOINT COUNTER IV",
		TrophyTier.Epic,
		UiIcon.Flag,
		"Finish a level with **20** checkpoints or more",
		false
	);

	public static readonly TrophyKind SightreadFour = new(
		"SIGHTREAD IV",
		TrophyTier.Epic,
		UiIcon.Eye,
		"Finish a level you have no record on with your first attempt\n-# **Author time|author** of **1:00|time** or more",
		false
	);

	public static readonly TrophyKind SkyHigh =
		new("SKY HIGH", TrophyTier.Epic, UiIcon.Cloud, "Beat a medal **3** steps above the hunt's goal", false)
		{
			MinimumTarget = HuntMedal.Author, Needs = settings => RunSettings.LadderIndex(settings.Goal) >= 3,
		};

	public static readonly TrophyKind Unbeaten = new(
		"UNBEATEN",
		TrophyTier.Epic,
		UiIcon.Gem,
		"Beat an **author time|author** nobody had beaten",
		false
	) { Needs = CanBeUnbeaten };

	public static readonly TrophyKind StreakThree =
		new("HOT STREAK III", TrophyTier.Rare, UiIcon.Lightning, "Take **7** targets in a row", false)
		{
			MinimumTarget = HuntMedal.Author, Targets = 7,
		};

	public static readonly TrophyKind CheckpointCounterThree = new(
		"CHECKPOINT COUNTER III",
		TrophyTier.Rare,
		UiIcon.Flag,
		"Finish a level with **15** checkpoints or more",
		false
	);

	public static readonly TrophyKind SightreadThree = new(
		"SIGHTREAD III",
		TrophyTier.Rare,
		UiIcon.Eye,
		"Finish a level you have no record on with your first attempt\n-# **Author time|author** of **30s|time** or more",
		false
	);

	public static readonly TrophyKind Overtime =
		new("OVERTIME HERO", TrophyTier.Rare, UiIcon.Alarm, "Take a target after the clock ran out", false)
		{
			MinimumTarget = HuntMedal.Author, Needs = settings => settings.Timed && settings.Overtime,
		};

	public static readonly TrophyKind PhotoFinish = new(
		"PHOTO FINISH",
		TrophyTier.Legendary,
		UiIcon.Camera,
		"Take a target by **0.001s|time** or less",
		false
	) { MinimumTarget = HuntMedal.Author };

	public static readonly TrophyKind CrushedIt = new(
		"CRUSHED IT",
		TrophyTier.Epic,
		UiIcon.Hammer,
		"Take a target at least **20%** faster than the **author time|author**",
		false
	);

	public static readonly TrophyKind TopGun = new(
		"TOP GUN",
		TrophyTier.Epic,
		UiIcon.Jet,
		"# Break the sound barrier\nDrive faster than **1235 km/h|speed**",
		false
	);

	public static readonly TrophyKind FirstHunt =
		new(
			"1ST TIME ATH",
			TrophyTier.Epic,
			UiIcon.Balloon,
			"Play Author Time Hunting for the first time\n-# Any hunt, anywhere",
			false
		)
		{
			Art = new AthImage("AuthorTimeHunting.Thumbnail.png"),
			CountsOnPlaylists = true,
			Needs = _ => Plugin.Instance.Services.Trophies.Of("1ST TIME ATH") == null,
		};

	public static readonly TrophyKind Sightseer = new(
		"SIGHTSEER",
		TrophyTier.Epic,
		UiIcon.Binoculars,
		"Spend **5 min|time** in photo mode in one hunt\n-# Outside an ATH Pause",
		false
	) { CountsOnPlaylists = true };

	public static readonly TrophyKind LoveAtFirstSight = new(
		"LOVE AT FIRST SIGHT",
		TrophyTier.Epic,
		UiIcon.HeartArrow,
		"Take a level on the first attempt, then grind it\n-# Finish it **10** more times",
		false
	) { MinimumTarget = HuntMedal.Author };

	public static readonly TrophyKind NoHands = new(
		"NO HANDS IS CRAZY",
		TrophyTier.Epic,
		UiIcon.NoHands,
		"Finish a level without touching anything\n-# No steering, no brake, no arms up",
		false
	);

	public static readonly TrophyKind Toboggan = new(
		"TOBOGGAN",
		TrophyTier.Epic,
		UiIcon.Snow,
		"Finish a level with no wheel left",
		false
	);

	public static readonly TrophyKind Comeback =
		new("COMEBACK", TrophyTier.Legendary, UiIcon.Climb, "Take a target in the clock's last **10s|time**", false)
		{
			MinimumTarget = HuntMedal.Author, Needs = settings => settings.Timed,
		};

	public static readonly TrophyKind Marathon = new(
		"MARATHON",
		TrophyTier.Rare,
		UiIcon.Signpost,
		"Play **50** levels or more in one hunt",
		false
	) { Levels = 50 };

	public static readonly TrophyKind Daredevil =
		new(
			"DAREDEVIL",
			TrophyTier.Rare,
			UiIcon.Sunglasses,
			"Take a target on a level you crashed on **10** times or more",
			false
		) { CountsOnPlaylists = true, MinimumTarget = HuntMedal.Author, Needs = settings => HasAttempts(settings, 11) };

	public static readonly TrophyKind Sleeptime =
		new("SLEEPTIME", TrophyTier.Rare, UiIcon.Sleep, "Take an ATH Pause of **5 min|time** or more", true)
		{
			CountsOnPlaylists = true, Needs = settings => settings.PauseAllowed,
		};

	public static readonly TrophyKind WheelieKing = new(
		"WHEELIE KING",
		TrophyTier.Rare,
		UiIcon.Bicycle,
		"Drive on just **2** wheels for **10s|time** in one go",
		false
	);

	public static readonly TrophyKind FrequentFlyer = new(
		"FREQUENT FLYER",
		TrophyTier.Rare,
		UiIcon.PaperPlane,
		"Spend **5 min|time** in the air in one hunt",
		false
	);

	public static readonly TrophyKind CatAstrophe = new(
		"CAT-ASTROPHE",
		TrophyTier.Rare,
		UiIcon.Paws,
		"Drive into a cat\n-# It is fine, it only jumps",
		true
	);

	public static readonly TrophyKind Archaeologist = new(
		"ARCHAEOLOGIST",
		TrophyTier.Rare,
		UiIcon.Museum,
		"Play a level made more than **5 years|time** ago",
		false
	);

	public static readonly TrophyKind UnderArrest = new(
		"UNDER ARREST",
		TrophyTier.Rare,
		UiIcon.ArmsUp,
		"Keep your arms up for **3 min|time** in one hunt",
		false
	) { CountsOnPlaylists = true };

	public static readonly TrophyKind HateAtFirstSight =
		new("HATE AT FIRST SIGHT", TrophyTier.Rare, UiIcon.Heartbreak, "Skip a level within **10s|time** of arriving on it", true)
		{
			CountsOnPlaylists = true, Place = TrophyPlace.Singleplayer,
		};

	public static readonly TrophyKind StreakTwo =
		new("HOT STREAK II", TrophyTier.Uncommon, UiIcon.Lightning, "Take **5** targets in a row", false)
		{
			MinimumTarget = HuntMedal.Author, Targets = 5,
		};

	public static readonly TrophyKind WorthIt =
		new(
			"WORTH IT",
			TrophyTier.Rare,
			UiIcon.Skip,
			"Spend a free skip on a long level\n-# **Author time|author** of **1:30|time** or more",
			false
		)
		{
			Sticker = UiMedal.Supercoin,
			Place = TrophyPlace.Singleplayer,
			Needs = settings => !settings.SkipsCost || settings.FreeSkips > 0,
		};

	public static readonly TrophyKind CheckpointCounterTwo = new(
		"CHECKPOINT COUNTER II",
		TrophyTier.Uncommon,
		UiIcon.Flag,
		"Finish a level with **10** checkpoints or more",
		false
	);

	public static readonly TrophyKind SightreadTwo = new(
		"SIGHTREAD II",
		TrophyTier.Uncommon,
		UiIcon.Eye,
		"Finish a level you have no record on with your first attempt\n-# **Author time|author** of **10s|time** or more",
		false
	);

	public static readonly TrophyKind CatPerson = new(
		"CAT PERSON",
		TrophyTier.Uncommon,
		UiIcon.Cat,
		"# Meet a cat\nDrive up to one on a level",
		false
	);

	public static readonly TrophyKind AnyPercent = new(
		"ANY%",
		TrophyTier.Uncommon,
		UiIcon.Wider,
		"Cross the finish with a checkpoint missed\n-# It counts for nothing, but it was fast",
		false
	);

	public static readonly TrophyKind AboveGoal =
		new("ABOVE AND BEYOND", TrophyTier.Uncommon, UiIcon.Rocket, "Beat a medal above the hunt's goal", false)
		{
			MinimumTarget = HuntMedal.Author, Needs = settings => RunSettings.LadderIndex(settings.Goal) >= 1,
		};

	public static readonly TrophyKind Pioneer =
		new("PIONEER", TrophyTier.Uncommon, UiIcon.Compass, "Finish a level nobody has a record on\n-# Outside Uncharted", false)
		{
			Needs = settings => settings.Pool == LevelPool.Any && !settings.LeavesOutUnrecorded &&
			                    settings.LeastRecords == 0 && !settings.DealsCards,
		};

	public static readonly TrophyKind NeverGiveUp =
		new("NEVER GIVE UP", TrophyTier.Uncommon, UiIcon.Fire, "Take a target after **30** attempts or more", false)
		{
			CountsOnPlaylists = true, MinimumTarget = HuntMedal.Author, Needs = settings => HasAttempts(settings, 30),
		};

	public static readonly TrophyKind Spotless =
		new("SPOTLESS", TrophyTier.Uncommon, UiIcon.Sparkles, "Take **10** targets without a crash or a lost wheel", false)
		{
			Place = TrophyPlace.Singleplayer, MinimumTarget = HuntMedal.Author, Targets = 10,
		};

	public static readonly TrophyKind FanClub =
		new("FAN CLUB", TrophyTier.Uncommon, UiIcon.Heart, "Take **3** targets by the same author", false)
		{
			MinimumTarget = HuntMedal.Author, Targets = 3,
		};

	public static readonly TrophyKind NightOwl = new(
		"NIGHT OWL",
		TrophyTier.Uncommon,
		UiIcon.Coffee,
		"Finish a hunt between **00:00|time** and **05:00|time**",
		false
	) { CountsOnPlaylists = true };

	public static readonly TrophyKind Flatliner =
		new("FLATLINER", TrophyTier.Common, UiIcon.Flatline, "Miss **3** levels in a row", true)
		{
			CountsOnPlaylists = true, Levels = 3,
		};

	public static readonly TrophyKind StayHydrated =
		new("STAY HYDRATED!", TrophyTier.Common, UiIcon.Droplet, "Take an ATH Pause of **30s|time** or more", true)
		{
			CountsOnPlaylists = true, Needs = settings => settings.PauseAllowed,
		};

	public static readonly TrophyKind OwnMap = new(
		"I WAS THERE WHEN IT WAS WRITTEN",
		TrophyTier.Uncommon,
		UiIcon.Pencil,
		"Get one of your own levels in a hunt on fully random levels",
		true
	) { Needs = settings => settings.Pool == LevelPool.Any };

	public static readonly TrophyKind Stubborn =
		new("STUBBORN", TrophyTier.Uncommon, UiIcon.Angry, "Miss a target after **25** attempts or more", true)
		{
			CountsOnPlaylists = true, Needs = settings => HasAttempts(settings, 25),
		};

	public static readonly TrophyKind Haunted = new(
		"HAUNTED",
		TrophyTier.Uncommon,
		UiIcon.Moon,
		"Miss **2** levels by the same author",
		true
	) { Levels = 2 };

	public static readonly TrophyKind GgEz =
		new("GG EZ", TrophyTier.Uncommon, UiIcon.One, "Take a target on the first attempt", false)
		{
			MinimumTarget = HuntMedal.Author,
		};

	public static readonly TrophyKind CheckpointCounter = new(
		"CHECKPOINT COUNTER",
		TrophyTier.Common,
		UiIcon.Flag,
		"Finish a level with **5** checkpoints or more",
		false
	);

	public static readonly TrophyKind Sightread = new(
		"SIGHTREAD",
		TrophyTier.Common,
		UiIcon.Eye,
		"Finish a level you have no record on with your first attempt\n-# Hands-free does not count",
		false
	);

	public static readonly TrophyKind Streak =
		new("HOT STREAK", TrophyTier.Common, UiIcon.Lightning, "Take **3** targets in a row", false)
		{
			MinimumTarget = HuntMedal.Author, Targets = 3,
		};

	public static readonly TrophyKind Globetrotter = new(
		"GLOBETROTTER",
		TrophyTier.Common,
		UiIcon.Globe,
		"Play levels by **10** different authors in one hunt",
		false
	) { Levels = 10 };

	public static readonly TrophyKind RunnerUp =
		new("RUNNER-UP", TrophyTier.Common, UiIcon.Award, "Leave a level with a Consolation Skip", true)
		{
			CountsOnPlaylists = true, Needs = settings => settings.HasSkipMedal,
		};

	public static readonly TrophyKind ConsolationPrize = new(
		"CONSOLATION PRIZE",
		TrophyTier.Uncommon,
		UiIcon.Heartbreak,
		"Get the medal after the other duelist won\n-# Duel only",
		true
	) { Needs = settings => settings.Duel };

	public static readonly TrophyKind TimeSink = new(
		"TIME SINK",
		TrophyTier.Common,
		UiIcon.Hourglass,
		"Spend **5 min|time** or more on one level",
		true
	) { CountsOnPlaylists = true };

	public static readonly TrophyKind SkipHappy =
		new("SKIP HAPPY", TrophyTier.Common, UiIcon.Skip, "Pay for **3** skips in one hunt", true)
		{
			CountsOnPlaylists = true, Place = TrophyPlace.Singleplayer, Levels = 3, Needs = settings => settings.SkipsCost,
		};

	public static readonly TrophyKind WrittenOff =
		new("WRITTEN OFF", TrophyTier.Common, UiIcon.Trash, "Write a level off as broken", true)
		{
			CountsOnPlaylists = true, Place = TrophyPlace.Singleplayer,
		};

	public static readonly TrophyKind Crashes =
		new("CRASH TEST DUMMY", TrophyTier.Common, UiIcon.Cone, "Crash", true) { CountsOnPlaylists = true };

	public static readonly TrophyKind Wheels =
		new("WHEEL COLLECTOR", TrophyTier.Common, UiIcon.Wheel, "Lose a wheel", true) { CountsOnPlaylists = true };

	public static readonly TrophyKind FullHouse =
		new("FULL HOUSE", TrophyTier.Epic, UiIcon.Dice, "Everyone in a lobby of **4** or more takes the same level", false)
		{
			Place = TrophyPlace.Multiplayer, Needs = WaitsForEveryone,
		};

	public static readonly TrophyKind TheCarry = new(
		"THE CARRY",
		TrophyTier.Epic,
		UiIcon.Shield,
		"End a hunt of **4** players or more with more medals than anyone else",
		false
	) { Place = TrophyPlace.Multiplayer };

	public static readonly TrophyKind BlockParty =
		new("BLOCK PARTY", TrophyTier.Rare, UiIcon.People, "Play ATH with **9** others or more", false)
		{
			Place = TrophyPlace.Multiplayer, CountsOnPlaylists = true,
		};

	public static readonly TrophyKind Sniper =
		new(
			"SNIPER",
			TrophyTier.Rare,
			UiIcon.Bullseye,
			"Take **5** levels in one hunt after someone else was first\n-# With **4** players or more",
			false
		) { Place = TrophyPlace.Multiplayer, Levels = 5, Needs = WaitsForSecond };

	public static readonly TrophyKind FirstBlood = new(
		"FIRST BLOOD",
		TrophyTier.Rare,
		UiIcon.Droplet,
		"Be the first to take **5** levels in one hunt\n-# With **4** players or more",
		false
	) { Place = TrophyPlace.Multiplayer, Levels = 5 };

	public static readonly TrophyKind FriendsForever =
		new("FRIENDS 4EVER <333", TrophyTier.Uncommon, UiIcon.Heart, "Play ATH with **3** others or more", false)
		{
			Place = TrophyPlace.Multiplayer, CountsOnPlaylists = true,
		};

	public static readonly TrophyKind ClosestWin = new(
		"CLOSEST WIN",
		TrophyTier.Stats,
		UiIcon.Closer,
		"The target you beat by the smallest gap",
		false
	);

	public static readonly TrophyKind BiggestWin = new(
		"BIGGEST WIN",
		TrophyTier.Stats,
		UiIcon.Wider,
		"The target you beat by the biggest gap",
		false
	);

	public static readonly TrophyKind Speedrun = new(
		"SPEEDRUNNER",
		TrophyTier.Stats,
		UiIcon.Stopwatch,
		"The target you took the quickest, from arriving on the level",
		false
	);

	public static readonly TrophyKind TopSpeed = new(
		"TOP SPEED",
		TrophyTier.Stats,
		UiIcon.Speedometer,
		"The fastest you went through a checkpoint",
		false
	);

	public static readonly TrophyKind SoClose = new(
		"SO CLOSE",
		TrophyTier.Stats,
		UiIcon.Bullseye,
		"The target you missed by the smallest gap",
		false
	);

	public static readonly TrophyKind TriesPerTarget = new(
		"ATTEMPTS PER TARGET",
		TrophyTier.Stats,
		UiIcon.Repeat,
		"How many attempts a target took you, on average",
		false
	);

	public static readonly TrophyKind TimePerTarget = new(
		"TIME PER TARGET",
		TrophyTier.Stats,
		UiIcon.History,
		"How long a target took you, on average, from arriving on the level",
		false
	);

	public static readonly TrophyKind FewestTries = new(
		"FEWEST ATTEMPTS",
		TrophyTier.Stats,
		UiIcon.Check,
		"The target that took you the fewest attempts",
		false
	);

	public static readonly TrophyKind TimeWasted = new(
		"TIME WASTED",
		TrophyTier.Stats,
		UiIcon.Skull,
		"The time you spent on levels you skipped for a penalty",
		false
	);

	public static readonly TrophyKind MostPlayedAuthor = new(
		"MOST PLAYED AUTHOR",
		TrophyTier.Stats,
		UiIcon.People,
		"The mapper whose levels came up the most",
		false
	);

	public static readonly TrophyKind TotalCheckpoints = new(
		"CHECKPOINTS",
		TrophyTier.Stats,
		UiIcon.Flag,
		"Every checkpoint of every level in this hunt",
		false
	);

	public static readonly TrophyKind MostCheckpoints = new(
		"MOST CHECKPOINTS",
		TrophyTier.Stats,
		UiIcon.Flag,
		"The level with the most checkpoints",
		false
	);

	public static readonly TrophyKind FewestCheckpoints = new(
		"FEWEST CHECKPOINTS",
		TrophyTier.Stats,
		UiIcon.Flag,
		"The level with the fewest checkpoints",
		false
	);

	public static readonly TrophyKind MostCrashes = new(
		"MOST CRASHES",
		TrophyTier.Stats,
		UiIcon.Octagon,
		"The level you crashed on the most",
		false
	);

	public static readonly TrophyKind Distance = new(
		"DISTANCE",
		TrophyTier.Stats,
		UiIcon.Rulers,
		"How far you drove in this hunt",
		false
	);

	public static readonly TrophyKind SurfacesDriven = new(
		"SURFACES",
		TrophyTier.Stats,
		UiIcon.Pie,
		"Which surfaces you drove on, and how much of your time on the ground each took",
		false
	);

	public static readonly TrophyKind OnWheels = new(
		"ON WHEELS",
		TrophyTier.Stats,
		UiIcon.Bars,
		"How much of your time you spent on 4, 3, 2 or 1 wheels, or in the air",
		false
	);

	public static readonly TrophyKind LongestAirtime = new(
		"LONGEST AIRTIME",
		TrophyTier.Stats,
		UiIcon.Feather,
		"Your longest time in the air in one go, all wheels off the ground",
		false
	);

	public static readonly TrophyKind Hunts = new(
		"HUNTS",
		TrophyTier.Stats,
		UiIcon.Flag,
		"Every hunt you played, aborted ones too",
		false
	);

	public static readonly TrophyKind LevelsPlayed = new(
		"LEVELS PLAYED",
		TrophyTier.Stats,
		UiIcon.Playlist,
		"Every level of every hunt",
		false
	);

	public static readonly TrophyKind TargetsTaken = new(
		"TARGETS TAKEN",
		TrophyTier.Stats,
		UiIcon.Trophy,
		"Every target you took, in every hunt",
		false
	);

	public static readonly TrophyKind TotalAttempts = new(
		"ATTEMPTS",
		TrophyTier.Stats,
		UiIcon.Restart,
		"Every attempt you drove, in every hunt",
		false
	);

	public static readonly TrophyKind TimeDriven = new(
		"TIME DRIVEN",
		TrophyTier.Stats,
		UiIcon.Alarm,
		"How long you drove, over every hunt",
		false
	);

	public static readonly TrophyKind TotalCrashes = new(
		"CRASHES",
		TrophyTier.Stats,
		UiIcon.Cone,
		"Every crash, in every hunt",
		false
	);

	public static readonly TrophyKind TotalDistance = new(
		"TOTAL DISTANCE",
		TrophyTier.Stats,
		UiIcon.Rulers,
		"How far you drove, over every hunt",
		false
	);

	public static readonly TrophyKind BestHunt = new(
		"BEST HUNT",
		TrophyTier.Stats,
		UiIcon.Award,
		"The most targets you took in one hunt",
		false
	);

	public static readonly IReadOnlyList<TrophyKind> All =
	[
		FlawlessRun, Yahtzee, BountyHunter, JackOfAllTradesTwo, Riolu, AbsoluteOiia, BigThree, DejaVu, JackOfAllTrades,
		Kleptomancy, PhotoFinish, Purist, Comeback, NewBest, StreakFive, CheckpointCounterFive, SightreadFive, SkyHigh,
		Unbeaten, CrushedIt, TopGun, FirstHunt, NoHands, Toboggan, Sightseer, LoveAtFirstSight, StreakFour,
		CheckpointCounterFour, SightreadFour, Overtime, Archaeologist, UnderArrest, Marathon, Daredevil, WheelieKing,
		FrequentFlyer, HateAtFirstSight, Sleeptime, CatAstrophe, StreakThree, CheckpointCounterThree, SightreadThree, WorthIt,
		AboveGoal, Pioneer, NeverGiveUp, Spotless, FanClub, NightOwl, GgEz, OwnMap, Stubborn, Haunted, ConsolationPrize,
		StreakTwo, CheckpointCounterTwo, SightreadTwo, AnyPercent, CatPerson, Streak, Globetrotter, RunnerUp, TimeSink,
		SkipHappy, WrittenOff, Crashes, Wheels, Flatliner, StayHydrated, CheckpointCounter, Sightread, FullHouse, TheCarry,
		BlockParty, Sniper, FirstBlood, FriendsForever, ClosestWin, BiggestWin, Speedrun, TopSpeed, SoClose, TriesPerTarget,
		TimePerTarget, FewestTries, TimeWasted, MostPlayedAuthor, MostCrashes, LongestAirtime, Distance, SurfacesDriven,
		OnWheels, TotalCheckpoints, MostCheckpoints, FewestCheckpoints,
	];

	/// <summary>Every trophy the collection shows and counts: all of them, the stats aside.</summary>
	public static readonly IReadOnlyList<TrophyKind> Collectible = All.Where(kind => kind.Tier != TrophyTier.Stats).ToList();

	/// <summary>The titles trophies were stored under before they were renamed, and their names now.</summary>
	private static readonly Dictionary<string, string> _renamed = new()
	{
		["UNCHARTED"] = "PIONEER",
		["RECORD THIEF"] = "BOUNTY HUNTER",
		["WR HITMAN"] = "BOUNTY HUNTER",
		["FIRST TRY"] = "GG EZ",
		["FLAWLESS RUN"] = "FLAWLESS HUNT",
		["TRIES PER TARGET"] = "ATTEMPTS PER TARGET",
		["FEWEST TRIES"] = "FEWEST ATTEMPTS",
		["THE JACKSON 5"] = "KLEPTOMANCY",
		["JACK OF ALL TRAITS"] = "JACK OF ALL TRADES",
		["JACK OF ALL TRAITS II"] = "JACK OF ALL TRADES II",
		["HATE ON FIRST SIGHT"] = "HATE AT FIRST SIGHT",
		["I WAS HERE WHEN IT WAS WRITTEN"] = "I WAS THERE WHEN IT WAS WRITTEN",
	};

	public static Color32 ColorOf(TrophyTier tier)
	{
		return tier switch
		{
			TrophyTier.Uncommon => Color.Style.Tier.Uncommon,
			TrophyTier.Rare => Color.Style.Tier.Rare,
			TrophyTier.Epic => Color.Style.Tier.Epic,
			TrophyTier.Legendary => Color.Style.Tier.Legendary,
			TrophyTier.Mythic => Color.Style.Tier.Mythic,
			TrophyTier.Stats => Color.Style.Tier.Stats,
			_ => Color.Style.Tier.Common,
		};
	}

	/// <summary>The title a trophy goes by now, for one stored under an older name.</summary>
	public static string CurrentTitle(string title)
	{
		if (title == null || !_renamed.ContainsKey(title))
		{
			return title;
		}

		return _renamed[title];
	}

	public static string NameOf(TrophyPlace place)
	{
		return place switch
		{
			TrophyPlace.Multiplayer => "Multiplayer Only",
			TrophyPlace.Singleplayer => "Singleplayer Only",
			_ => "Everywhere",
		};
	}

	/// <summary>The trophy a stored run calls <paramref name="title" />; one no longer handed out stays common.</summary>
	public static TrophyKind Named(string title, bool fun)
	{
		string current = CurrentTitle(title);

		return All.FirstOrDefault(kind => kind.Title == current) ??
		       new TrophyKind(current, TrophyTier.Common, UiIcon.Trophy, "", fun);
	}

	/// <summary>Not where somebody already has the author time, or a medal above it, on every level.</summary>
	private static bool CanBeUnbeaten(RunSettings settings)
	{
		return settings.Pool != LevelPool.Beaten ||
		       RunSettings.LadderIndex(settings.BeatenMedal) > RunSettings.LadderIndex(HuntMedal.Author);
	}

	private static bool HasAttempts(RunSettings settings, int needed)
	{
		return settings.AttemptLimit == 0 || settings.AttemptLimit >= needed;
	}

	/// <summary>Whether the hunt's levels can have a world record to beat.</summary>
	private static bool HasRecords(RunSettings settings)
	{
		return settings.Pool != LevelPool.NoRecords;
	}

	/// <summary>Whether a quota needs the medal of everyone in a lobby of 4.</summary>
	private static bool QuotaTakesFour(RunSettings settings)
	{
		if (settings.QuotaPlayers > 0)
		{
			return settings.QuotaPlayers >= 4;
		}

		return settings.QuotaPercent > 75 || settings.QuotaLeast >= 4;
	}

	/// <summary>Not where the lobby moves on before all 4 players of a small lobby can have the medal.</summary>
	private static bool WaitsForEveryone(RunSettings settings)
	{
		return WaitsForSecond(settings) && (!settings.HasQuota || QuotaTakesFour(settings));
	}

	/// <summary>Not where the first medal already moves the lobby on.</summary>
	private static bool WaitsForSecond(RunSettings settings)
	{
		return settings.Advance switch
		{
			LevelAdvance.SnipeWindow => settings.SnipeSeconds > 0,
			LevelAdvance.Quota => settings.QuotaPlayers != 1,
			LevelAdvance.SnipeOrQuota => settings.SnipeSeconds > 0 && settings.QuotaPlayers != 1,
			_ => true,
		};
	}
}
