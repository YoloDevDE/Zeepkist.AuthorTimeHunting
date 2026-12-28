namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     The words a rule code is spelled in. A code is a position in each list, so a word never moves, changes or
///     goes: that would change what every shared code means. No word is the start of another in the same list.
/// </summary>
public static class RuleWords
{
	/// <summary>The first two words of a code.</summary>
	public static readonly string[] Adjectives =
	[
		"brave", "bold", "calm", "eager", "fancy", "gentle", "happy", "jolly", "kind", "lucky", "merry", "nimble",
		"proud", "quick", "swift", "witty", "zesty", "agile", "bright", "brisk", "bubbly", "cheery", "chill", "clever",
		"cosmic", "crafty", "crisp", "curly", "daring", "dapper", "dizzy", "dreamy", "dusty", "epic", "fiery", "fluffy",
		"frosty", "funky", "fuzzy", "giant", "glossy", "golden", "goofy", "grand", "groovy", "handy", "hasty", "hearty",
		"heroic", "humble", "icy", "jazzy", "jumpy", "keen", "lively", "lofty", "loud", "loyal", "lunar", "magic",
		"mellow", "mighty", "misty", "modest", "mossy", "noble", "nifty", "odd", "peppy", "perky", "plucky", "polite",
		"quiet", "quirky", "rapid", "rowdy", "royal", "rusty", "salty", "sandy", "savvy", "shiny", "silent", "silly",
		"sleek", "slick", "sly", "smooth", "snappy", "snowy", "solar", "sonic", "sparkly", "speedy", "spicy", "spiffy",
		"sporty", "steady", "stormy", "sturdy", "sunny", "super", "swanky", "tidy", "tiny", "trusty", "turbo", "vivid",
		"wacky", "wild", "windy", "wise", "wobbly", "zany", "zippy", "amber", "azure", "coral", "crimson", "cyan",
		"indigo", "ivory", "jade", "lemon", "lilac", "lime", "minty", "olive", "orange", "pink", "plum", "purple",
		"ruby", "scarlet", "silver", "teal", "violet", "white", "yellow", "black", "blue", "green", "red", "brown",
		"gray", "cobalt", "copper", "bronze", "cherry", "peach", "sage", "navy", "maroon", "beige", "active", "airy",
		"alert", "ample", "astral", "atomic", "balmy", "bouncy", "breezy", "bumpy", "busy", "candid", "chunky", "classy",
		"cozy", "cuddly", "cute", "dashing", "dazzling", "deft", "dotty", "dynamic", "earnest", "elated", "electric",
		"elegant", "exact", "fabled", "famous", "fast", "feisty", "fizzy", "flashy", "fleet", "flying", "fond", "free",
		"fresh", "frisky", "gallant", "giddy", "gleaming", "glad", "gusty", "hardy", "hyper", "ideal", "jaunty",
		"jovial", "joyful", "juicy", "kooky", "lanky", "lavish", "lazy", "limber", "lush", "major", "mini", "neat",
		"nervy", "noisy", "nutty", "oaken", "ornate", "pearly", "plush", "polar", "posh", "prime", "punchy", "quaint",
		"radiant", "regal", "rocky", "rosy", "rugged", "rustic", "scrappy", "shaggy", "sharp", "simple", "sincere",
		"sleepy", "slim", "smart", "smiley", "snazzy", "snug", "soft", "spunky", "square", "stable", "stellar", "stoic",
		"sublime", "subtle", "sugary", "swell", "tall", "tame", "tangy"
	];

	/// <summary>The third word of a code.</summary>
	public static readonly string[] Nouns =
	[
		"soapbox", "wheel", "ramp", "loop", "booster", "checkpoint", "finish", "flag", "helmet", "kart", "racer",
		"driver", "rider", "pilot", "track", "lane", "curve", "corner", "hill", "slope", "jump", "tunnel", "bridge",
		"pipe", "gate", "banner", "trophy", "medal", "podium", "lap", "axle", "spoke", "bolt", "gear", "piston",
		"rocket", "comet", "meteor", "planet", "moon", "cactus", "canyon", "cliff", "desert", "dune", "forest",
		"glacier", "island", "jungle", "lake", "meadow", "mountain", "ocean", "river", "valley", "volcano", "beach",
		"harbor", "castle", "tower", "temple", "village", "garden", "badger", "beaver", "bison", "camel", "cheetah",
		"cobra", "condor", "coyote", "dolphin", "donkey", "eagle", "falcon", "ferret", "gecko", "goose", "gopher",
		"hamster", "hedgehog", "heron", "hippo", "iguana", "jackal", "koala", "lemur", "lizard", "llama", "lobster",
		"magpie", "marmot", "moose", "otter", "owl", "panda", "parrot", "pelican", "penguin", "pigeon", "puffin",
		"rabbit", "raccoon", "raven", "rhino", "salmon", "seal", "shark", "sloth", "snail", "sparrow", "squid", "tiger",
		"toucan", "turtle", "walrus", "weasel", "whale", "wombat", "yak", "zebra", "frog", "duck", "spoiler", "bumper",
		"engine", "nitro", "turbine", "anchor", "anvil", "apple", "arrow", "balloon", "banjo", "barrel", "basket",
		"beacon", "biscuit", "blanket", "blizzard", "bonfire", "bottle", "bucket", "button", "cabin", "candle", "cannon",
		"canoe", "carrot", "cavern", "chimney", "cloud", "clover", "compass", "cookie", "cottage", "crater", "crown",
		"cupcake", "dagger", "diamond", "dragon", "drum", "ember", "fountain", "gadget", "galaxy", "geyser", "goblet",
		"hammer", "harp", "hatchet", "jelly", "kettle", "kite", "ladder", "lantern", "lighthouse", "magnet", "mango",
		"mitten", "muffin", "nugget", "oasis", "orchard", "paddle", "pancake", "parachute", "pepper", "pickle", "pillow",
		"pinwheel", "pirate", "pizza", "plank", "pretzel", "pudding", "pumpkin", "puzzle", "quilt", "radar", "raft",
		"rainbow", "robot", "saddle", "sandwich", "satellite", "scooter", "shovel", "sled", "sprocket", "starfish",
		"summit", "sundae", "tadpole", "teapot", "thunder", "tornado", "tractor", "trumpet", "tulip", "umbrella",
		"unicorn", "vortex", "wagon", "waffle", "walnut", "wizard", "yacht", "acorn", "avocado", "bagel", "beetle",
		"blimp", "bobcat", "buffalo", "butterfly", "caravan", "chipmunk", "cricket", "dingo", "emu", "firefly",
		"flamingo", "gazelle", "gorilla", "grizzly", "hornet", "husky", "jaguar", "kangaroo", "kiwi", "ladybug", "lynx",
		"mammoth", "mantis"
	];

	/// <summary>The last word of a code.</summary>
	public static readonly string[] Verbs =
	[
		"sprints", "drifts", "zooms", "races", "rolls", "glides", "jumps", "flips", "spins", "dashes", "bounces",
		"cruises", "coasts", "swerves", "skids", "slides", "soars", "dives", "climbs", "crashes", "boosts", "brakes",
		"steers", "wobbles", "tumbles", "hops", "leaps", "skips", "darts", "zips", "whizzes", "rockets", "launches",
		"lands", "loops", "twirls", "swings", "sways", "wiggles", "waddles", "scoots", "scurries", "gallops", "trots",
		"marches", "wanders", "roams", "explores", "hunts", "seeks", "finds", "chases", "catches", "wins", "cheers",
		"laughs", "giggles", "grins", "smiles", "waves", "winks", "nods", "sings", "hums", "whistles", "dances",
		"juggles", "paints", "draws", "builds", "crafts", "cooks", "bakes", "reads", "writes", "dreams", "naps",
		"sleeps", "wakes", "yawns", "ponders", "wonders", "plans", "tinkers", "fixes", "polishes", "shines", "sparkles",
		"glows", "gleams", "blinks", "flashes", "rumbles", "roars", "howls", "chirps", "squeaks", "purrs", "buzzes",
		"clicks", "clanks", "rattles", "honks", "beeps", "toots", "splashes", "swims", "floats", "sails", "paddles",
		"surfs", "skates", "jogs", "strolls", "struts", "prances", "sneaks", "tiptoes", "hustles", "rushes", "hurries",
		"speeds", "overtakes", "competes", "triumphs", "celebrates", "delivers", "carries", "zigzags", "scrambles",
		"revs", "vrooms", "accelerates", "bolts", "charges", "drives", "pedals", "rides", "hikes", "scales", "vaults",
		"tackles", "pounces", "lunges", "skitters", "scampers", "frolics", "romps", "capers", "bobs", "weaves", "ducks",
		"dodges", "swirls", "whirls", "twists", "turns", "spirals", "arcs", "banks", "tilts", "leans", "rocks", "shakes",
		"shimmies", "jiggles", "quivers", "trembles", "flickers", "twinkles", "glitters", "dazzles", "beams", "radiates",
		"blooms", "sprouts", "grows", "blossoms", "thrives", "flourishes", "rises", "ascends", "descends", "drops",
		"falls", "slips", "trips", "stumbles", "staggers", "lurches", "limps", "crawls", "creeps", "slinks", "prowls",
		"stalks", "lurks", "hides", "peeks", "peers", "gazes", "stares", "watches", "listens", "hears", "sniffs",
		"tastes", "munches", "nibbles", "chews", "gobbles", "feasts", "snacks", "sips", "slurps", "gulps", "brews",
		"stirs", "mixes", "blends", "whisks", "tosses", "throws", "kicks", "punts", "passes", "shoots", "scores", "aims",
		"ventures", "travels", "journeys", "voyages", "migrates", "meanders", "rambles", "saunters", "ambles", "wades",
		"bathes", "dunks", "dips", "sprays", "sprinkles", "showers", "rains", "snows", "freezes", "melts", "thaws",
		"boils", "sizzles", "pops", "cracks", "snaps", "crackles"
	];


	/// <summary>
	///     The word after all the others, only when a run's rerolls, its clock at the finish or its pause are not the
	///     defaults. None of them is the end of a noun or a verb, so it always reads apart from the word before.
	/// </summary>
	public static readonly string[] Adverbs =
	[
		"boldly", "calmly", "gladly", "kindly", "neatly", "openly", "proudly", "quickly", "quietly", "rapidly", "safely",
		"smoothly", "softly", "swiftly", "warmly", "wisely", "brightly", "briskly", "cheerfully", "cleverly", "daringly",
		"eagerly", "fairly", "firmly", "gently", "happily", "honestly", "humbly", "jauntily", "jovially", "keenly",
		"lightly", "lively", "loudly", "madly", "merrily", "nobly", "playfully", "politely", "promptly", "sharply",
		"simply"
	];

	/// <summary>
	///     The very last word of a code, only when a level gives a limited number of attempts: 1, 2, 3, 5 or 10. None of
	///     them is the end of a word in another list.
	/// </summary>
	public static readonly string[] Attempts = ["once", "twice", "thrice", "fivefold", "tenfold"];
}
