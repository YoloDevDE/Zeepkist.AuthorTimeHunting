using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AuthorTimeHunting.Service;
using FMOD;
using FMOD.Studio;
using FMODSyntax;
using FMODUnity;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Random = System.Random;

namespace AuthorTimeHunting.Sound;

/// <summary>
///     Every sound ATH plays, one method per <see cref="AthSound" />: its own tones, made here, and the game's own
///     events it borrows. Each plays at the volume its setting gives it, or not at all while it is turned off.
/// </summary>
public class HudSounds : IDisposable
{
	private const int _sampleRate = 44100;

	private const int _channels = 1;

	/// <summary>What every clip is scaled to once it is mixed.</summary>
	private const float _headroom = 0.95f;

	private const float _attackSeconds = 0.006f;
	private const float _decayRate = 5f;

	private const float _baseVolume = 0.9f;

	private const string _beepResource = "AuthorTimeHunting.CountdownBeep.wav";

	private const string _warHornResource = "AuthorTimeHunting.WarHorn.wav";

	private const float _semitonesPerOctave = 12f;

	/// <summary>Where the beep's top end is cut off. Above it the recording rasps in the ear.</summary>
	private const float _softenHz = 2400f;

	/// <summary>The valley the snipe start echoes in: how long it rings, when the echo comes in, how bright and how loud.</summary>
	private const float _reverbMs = 4500f;

	private const float _reverbEarlyMs = 20f;

	private const float _reverbLateMs = 40f;

	private const float _reverbHighDecay = 60f;

	private const float _reverbHighCutHz = 6000f;

	private const float _reverbLateShare = 70f;

	private const float _reverbDecibels = -4f;

	/// <summary>How loud the war horn and the deep ship horn under it are. The limiter behind the reverb keeps them clean.</summary>
	private const float _warHornVolume = 1.6f;

	private const float _shipHornVolume = 0.8f;

	/// <summary>The ship horn tuned to the war horn, in semitones from the F the game's boat horn blows: a G# two octaves below.</summary>
	private const float _shipHornSemitones = -21.35f;

	/// <summary>The limiter behind the reverb: the loudest it lets through, and how slowly it lets go.</summary>
	private const float _limiterDecibels = -0.5f;

	private const float _limiterReleaseMs = 200f;

	/// <summary>When the war horn fades out, as its recording breaks off at the end: the reverb rings on instead.</summary>
	private const float _warHornFadeStart = 2.6f;

	private const float _warHornFadeEnd = 4.2f;

	private const float _fullVolume = 1f;

	/// <summary>The medals are heard often, so they sit well under the rest.</summary>
	private const float _medalVolume = 0.45f;

	/// <summary>The medal warnings nag rather than announce, so they sit under the medals.</summary>
	private const float _warningVolume = 0.35f;

	/// <summary>How long a warning pip fades in and out: just enough that it does not click.</summary>
	private const float _pipFadeSeconds = 0.004f;

	/// <summary>How much third harmonic a pip has: a plain tone with the slight edge of a piezo beeper.</summary>
	private const float _pipEdge = 0.15f;

	/// <summary>The clock's ticks only accompany the count, so they sit under the medals.</summary>
	private const float _tickVolume = 0.3f;

	/// <summary>
	///     The last minute's clockwork: as loud as it gets at zero, how quiet it starts a minute before, how much
	///     quieter a quarter tick is than the tick on a whole second, and how much lower that tick sounds.
	/// </summary>
	private const float _clockworkVolume = 0.35f;

	private const float _clockworkStart = 0.15f;

	private const float _quarterTickShare = 0.45f;

	private const float _secondTickPitch = 0.75f;

	/// <summary>The stopwatch's clicks, and the final attempt's warning with how long it waits for the amber light's beep.</summary>
	private const float _clickVolume = 0.35f;

	private const float _finalAttemptVolume = 0.7f;

	private const float _afterLampSeconds = 0.4f;

	/// <summary>The clock's ticks: how many, how far apart, and how high. Together as long as the summary's count.</summary>
	private const int _ticks = 12;

	private const float _tickGap = 0.065f;

	private const float _tickHz = 1760f;

	private const float _tickSeconds = 0.03f;

	private const float _ownPitch = 1f;

	private const float _now = 0f;

	/// <summary>
	///     The heartbeat: how long its clip is, when its second and softer thump comes, how low the two are, and how fast they
	///     die away. It starts at a share of its volume.
	/// </summary>
	private const float _heartSeconds = 0.42f;

	private const float _secondThumpAt = 0.17f;

	private const float _firstThumpHz = 58f;

	private const float _secondThumpHz = 72f;

	private const float _secondThumpShare = 0.65f;

	private const float _thumpDecay = 16f;

	private const float _heartVolume = 0.9f;

	private const float _heartStart = 0.45f;

	/// <summary>How far apart the last ten seconds' beeps are.</summary>
	private const float _countSeconds = 1f;

	/// <summary>
	///     The gong overtime starts with: how long it rings, how low it is, how its overtones lie over the note and how loud
	///     they are, and how fast it dies away, the higher ones faster. A softer tone a hair beside each makes it shimmer.
	/// </summary>
	private const float _gongSeconds = 3f;

	private const float _gongHz = 77.8f;

	private const float _gongDecay = 1f;

	private const float _gongAttack = 0.012f;

	private const float _gongShimmerHz = 1.1f;

	private const float _gongShimmer = 0.3f;

	private const float _gongVolume = 1.4f;

	/// <summary>
	///     The snipe's war horn over the gong, which is tuned to it: so much lower than recorded that it drags, in semitones,
	///     and the same horn an octave under it. Both are dry and without their top end, and fade out early, in seconds from
	///     their start. A limiter keeps the three from clipping.
	/// </summary>
	private const float _overtimeHornSemitones = -5f;

	private const float _deepHornSemitones = _overtimeHornSemitones - _semitonesPerOctave;

	private const float _overtimeHornVolume = 1.1f;

	private const float _overtimeHornFadeStart = 2.2f;

	private const float _overtimeHornFadeEnd = 4.2f;

	/// <summary>How far apart the start lamps come when the settings play them.</summary>
	private const float _lampGapSeconds = 0.6f;

	/// <summary>How many semitones the highlights' cling climbs at most, so a long recap does not end up shrill.</summary>
	private const int _awardTopStep = 7;

	/// <summary>How fast a horn note swells in and dies away: enough to part the notes, not enough to click.</summary>
	private const float _hornAttackSeconds = 0.04f;

	private const float _hornReleaseSeconds = 0.08f;

	/// <summary>The horn's wobble: it sets in late, so only a held note gets it, about half a semitone wide.</summary>
	private const float _vibratoDelaySeconds = 0.4f;

	private const float _vibratoDepth = 0.03f;

	private const float _vibratoHz = 5.5f;

	/// <summary>
	///     A kazoo's buzz: how many harmonics it has, where the hum through the membrane is loudest and how wide that
	///     is, and how hard the buzz is clipped.
	/// </summary>
	private const int _kazooHarmonics = 14;

	private const float _kazooFormantHz = 1300f;

	private const float _kazooFormantWidthHz = 700f;

	private const float _kazooDrive = 0.9f;

	/// <summary>How a kazoo singer starts a note: a little flat, sliding up to it.</summary>
	private const float _kazooScoop = 0.95f;

	private const float _kazooScoopSeconds = 0.06f;

	private const float _kazooVibratoHz = 5.6f;

	private const float _kazooVibratoDepth = 0.012f;

	/// <summary>
	///     The Mythic reveal, after the opening of Richard Strauss' "Also sprach Zarathustra", whose notes are in the
	///     public domain: an organ swelling, three phrases of a slowly rising trumpet, a chord turning between major
	///     and minor and timpani left and right, then the climax the cards come on. Seconds from its start.
	/// </summary>
	public const float MythicClimaxSeconds = 25.7f;

	private const float _mythicSeconds = 40f;

	/// <summary>
	///     The finale after the climax, while the cards are on: timpani left and right on every beat, a roll, and a
	///     last hit with the chord struck again and held to the end.
	/// </summary>
	private const int _finaleHits = 16;

	private const float _finaleGap = 0.4f;

	public const float MythicFinalHitSeconds = 35f;

	/// <summary>The organ under it all: its low C, how long it takes to swell in, and how long to die away at the end.</summary>
	private const float _pedalHz = 32.7f;

	private const float _pedalSwellSeconds = 5f;

	private const float _pedalReleaseSeconds = 2.5f;

	/// <summary>How loud each part plays against the others.</summary>
	private const float _pedalVolume = 0.5f;

	private const float _trumpetVolume = 0.8f;

	private const float _choirVolume = 0.55f;

	/// <summary>How far left and right the two timpani stand: -1 is all left, 1 all right.</summary>
	private const float _timpaniPan = 0.8f;

	/// <summary>The two timpani of the phrases, a fourth apart, and how long the roll before the climax lasts.</summary>
	private const float _lowTimpaniHz = 49f;

	private const float _highTimpaniHz = 65.41f;

	private const float _climaxRollSeconds = 1.5f;

	private const float _rollGap = 0.045f;

	/// <summary>When in a phrase its chord comes, and when its timpani start.</summary>
	private const float _chordAt = 5.2f;

	private const float _timpaniAt = 6.6f;

	/// <summary>How long a timpani hit rings and how fast it dies.</summary>
	private const float _timpaniSeconds = 1.4f;

	private const float _timpaniDecay = 3.5f;

	/// <summary>The cymbal: how loud against a full timpani hit, how fast it dies, and the noise it is made of.</summary>
	private const float _cymbalLoudness = 0.6f;

	private const float _cymbalDecay = 2.2f;

	private const int _cymbalSeed = 7;

	/// <summary>
	///     The drums under the Legendary fanfare, timed to it: a timpani hit as it starts, a roll up to the last
	///     chord, and a hit with a cymbal crash on that chord. The timpani is the G.
	/// </summary>
	private const float _fanfareDrumsSeconds = 3.4f;

	private const float _fanfareRollStart = 0.91f;

	private const int _fanfareRollHits = 10;

	private const float _fanfareCrashAt = 1.36f;

	/// <summary>How loud the kazoos behind the Legendary fanfare are against its trumpets: an accompaniment.</summary>
	private const float _fanfareKazooLoudness = 0.3f;

	private const float _fanfareTimpaniHz = 98f;

	/// <summary>How long the NEW PB sound is, and how loud its timpani is against the stamp's thud.</summary>
	private const float _personalBestSeconds = 1.6f;

	private const float _personalBestTimpani = 0.7f;

	/// <summary>
	///     The stamp on the level summary: a low thud dropping in pitch, under a knock of noise, gone in a moment.
	/// </summary>
	private const float _stampSeconds = 0.2f;

	private const float _stampHighHz = 160f;

	private const float _stampLowHz = 60f;

	private const float _stampDrop = 40f;

	private const float _stampDecay = 28f;

	private const float _knockDecay = 180f;

	private const float _knockLoudness = 0.5f;

	private const int _knockSeed = 11;

	/// <summary>A click's scrape of metal: how fast it dies away, how loud it is, and how dull, from 0 to 1.</summary>
	private const float _scrapeDecay = 420f;

	private const float _scrapeLoudness = 0.55f;

	private const float _scrapeDullness = 0.7f;

	/// <summary>How much of a click's ringing is left at its end, as a power of e.</summary>
	private const float _clickDecay = 6f;

	private const float _stampVolume = 0.6f;

	/// <summary>The samples of one cycle of the buzz, worked out once per note and then only read.</summary>
	private const int _cycleSamples = 1024;

	/// <summary>The gong's overtones: where each lies over the note, and how loud it is.</summary>
	private static readonly (float Ratio, float Loudness)[] _gongPartials =
	[
		(1f, 1f), (1.5f, 0.45f), (2.02f, 0.5f), (2.76f, 0.2f), (3.4f, 0.1f),
	];

	/// <summary>The partials every clip is built from, as a share of the fundamental.</summary>
	private static readonly float[] _partials = [1f, 0.34f, 0.16f, 0.07f];

	/// <summary>The horn's partials: many and strong, so it blares like brass instead of ringing like a bell.</summary>
	private static readonly float[] _brassPartials = [1f, 0.7f, 0.5f, 0.35f, 0.22f, 0.12f];

	/// <summary>One cycle of the horn's wave, worked out once, so a long held note is read off it instead of summed.</summary>
	private static readonly float[] _brassCycle = BrassCycle();

	/// <summary>One tick of an analog clock: a short, high click that dies away at once.</summary>
	private static readonly Tone[] _clockworkNotes = [new(3200f, 0f, 0.025f)];

	/// <summary>
	///     The knocks of a stopwatch's button: pressed and let go as the clock starts, one deep clack as it stops, two soft
	///     ones for a pause. Each rings as high as its case and for as long as it takes to die away.
	/// </summary>
	private static readonly Tone[] _clockStartKnocks = [new(620f, 0f, 0.035f), new(980f, 0.07f, 0.025f)];

	private static readonly Tone[] _clockStopKnocks = [new(380f, 0f, 0.06f)];

	private static readonly Tone[] _clockPauseKnocks = [new(480f, 0f, 0.04f), new(480f, 0.15f, 0.04f)];

	/// <summary>The level's last attempt begins: two small notes down.</summary>
	private static readonly Tone[] _finalAttemptNotes = [new(932.33f, 0f, 0.12f), new(739.99f, 0.13f, 0.25f)];

	/// <summary>The choir's singers, each tuned a few cents off the note, so together they sound like a crowd.</summary>
	private static readonly float[] _choirCents = [-14f, -5f, 5f, 13f];

	/// <summary>When each of the Mythic reveal's three phrases starts.</summary>
	private static readonly float[] _phraseStarts = [1.5f, 10.5f, 19.5f];

	/// <summary>The trumpet of a phrase: C, G and the high C, each held, relative to the phrase.</summary>
	private static readonly Tone[] _trumpetCall = [new(261.63f, 0f, 1.5f), new(392f, 1.6f, 1.5f), new(523.25f, 3.2f, 2f)];

	/// <summary>The timpani of a phrase, low and high in turn, coming quicker and quicker, relative to their start.</summary>
	private static readonly float[] _timpaniHits = [0f, 0.45f, 0.85f, 1.2f, 1.5f, 1.75f, 1.95f, 2.12f, 2.27f];

	/// <summary>C major spread over three octaves, with its third, which a minor chord takes a semitone down.</summary>
	private static readonly float[] _chordRoot = [130.81f, 196f, 261.63f, 392f, 523.25f];

	private static readonly float[] _majorThirds = [329.63f, 659.25f];

	private static readonly float[] _minorThirds = [311.13f, 622.25f];

	/// <summary>The last phrase's chord, climbing into the climax instead of sinking: G major, spread high.</summary>
	private static readonly float[] _dominant = [196f, 246.94f, 293.66f, 392f, 493.88f, 587.33f, 783.99f];

	/// <summary>The climax's C major gets an octave more on top, so it rises over everything before it.</summary>
	private static readonly float[] _highOctave = [1046.5f, 1318.51f, 1567.98f];

	/// <summary>The Common tier: two soft bell notes, a fifth apart.</summary>
	private static readonly Tone[] _commonNotes = [new(1046.5f, 0f, 0.5f), new(1568f, 0.1f, 0.7f)];

	/// <summary>The Uncommon tier: G major rolled up quickly, brighter than Common.</summary>
	private static readonly Tone[] _uncommonNotes =
	[
		new(783.99f, 0f, 0.5f), new(987.77f, 0.07f, 0.5f), new(1174.66f, 0.14f, 0.8f),
	];

	/// <summary>The Rare tier: C major running up two octaves, every bell left to ring over the next.</summary>
	private static readonly Tone[] _rareNotes =
	[
		new(523.25f, 0f, 1.2f), new(659.25f, 0.06f, 1.2f), new(783.99f, 0.12f, 1.2f), new(1046.5f, 0.18f, 1.2f),
		new(1318.51f, 0.24f, 1.2f), new(1567.98f, 0.3f, 1.2f), new(2093f, 0.36f, 1.6f),
	];

	/// <summary>
	///     The Epic tier: F, G and C major, each chord rolled in, climbing to the top one and left to ring, a
	///     sparkle over the last.
	/// </summary>
	private static readonly Tone[] _epicNotes =
	[
		new(349.23f, 0f, 0.8f), new(440f, 0.02f, 0.8f), new(523.25f, 0.04f, 0.8f), new(698.46f, 0.06f, 0.8f),
		new(392f, 0.32f, 0.8f), new(493.88f, 0.34f, 0.8f), new(587.33f, 0.36f, 0.8f), new(783.99f, 0.38f, 0.8f),
		new(261.63f, 0.64f, 2f), new(523.25f, 0.66f, 2f), new(659.25f, 0.68f, 2f), new(783.99f, 0.7f, 2f),
		new(1046.5f, 0.72f, 2f), new(2093f, 0.9f, 1.2f), new(2637.02f, 0.96f, 1.2f), new(3135.96f, 1.02f, 1.4f),
	];

	/// <summary>
	///     The Legendary tier's fanfare on two trumpets: G, C, E up to a held G, then E, G up to a held high C, the
	///     second trumpet a third or a fifth under the held notes.
	/// </summary>
	private static readonly Tone[] _legendaryNotes =
	[
		new(392f, 0f, 0.14f), new(523.25f, 0.16f, 0.14f), new(659.25f, 0.32f, 0.14f), new(783.99f, 0.48f, 0.5f),
		new(659.25f, 0.48f, 0.5f), new(659.25f, 1f, 0.16f), new(783.99f, 1.18f, 0.16f), new(1046.5f, 1.36f, 1.3f),
		new(783.99f, 1.36f, 1.3f), new(659.25f, 1.36f, 1.3f),
	];

	/// <summary>
	///     The game's own kazoo note blocks behind the trumpets, quiet: C major under the first held note, and again
	///     with the octave under the last. When each note starts, in order. Kazoo_01 is the note blocks' lowest,
	///     taken as C, a semitone a step.
	/// </summary>
	private static readonly (float At, string Path)[] _fanfareKazoos =
	[
		(0.48f, AudioEvents.Kazoo_01.Path), (0.48f, AudioEvents.Kazoo_05.Path), (0.48f, AudioEvents.Kazoo_08.Path),
		(1.36f, AudioEvents.Kazoo_01.Path), (1.36f, AudioEvents.Kazoo_05.Path), (1.36f, AudioEvents.Kazoo_08.Path),
		(1.36f, AudioEvents.Kazoo_13.Path),
	];

	/// <summary>The medal getting tight: two short pips, the way a radar detector first speaks up.</summary>
	private static readonly Tone[] _warningPips = [new(1760f, 0f, 0.06f), new(1760f, 0.11f, 0.06f)];

	/// <summary>The medal about to be gone: four quicker pips, a step higher.</summary>
	private static readonly Tone[] _alertPips =
	[
		new(1975.5f, 0f, 0.045f), new(1975.5f, 0.08f, 0.045f), new(1975.5f, 0.16f, 0.045f), new(1975.5f, 0.24f, 0.045f),
	];

	/// <summary>The medal gone: two longer pips stepping down.</summary>
	private static readonly Tone[] _missedPips = [new(1318.5f, 0f, 0.12f), new(987.8f, 0.17f, 0.22f)];

	/// <summary>The author time taken: C major rolled up an octave and left to ring.</summary>
	private static readonly Tone[] _authorNotes =
	[
		new(523.25f, 0f, 0.9f), new(659.25f, 0.08f, 0.82f), new(783.99f, 0.16f, 0.74f), new(1046.5f, 0.24f, 0.9f),
	];

	/// <summary>Gold taken: the same roll, shorter and lower, so the author time still has something to add.</summary>
	private static readonly Tone[] _goldNotes = [new(392f, 0f, 0.5f), new(493.88f, 0.08f, 0.45f), new(587.33f, 0.16f, 0.5f)];

	/// <summary>A skip that costs nothing: three quick light notes up, over before the next level loads.</summary>
	private static readonly Tone[] _freeSkipNotes =
	[
		new(1318.51f, 0f, 0.12f), new(1661.22f, 0.06f, 0.12f), new(1975.53f, 0.12f, 0.3f),
	];

	/// <summary>
	///     Moving on with the target taken: a quick bright run up C major to the octave, the top note left to
	///     ring.
	/// </summary>
	private static readonly Tone[] _targetSkipNotes =
	[
		new(1046.5f, 0f, 0.12f), new(1318.51f, 0.05f, 0.12f), new(1567.98f, 0.1f, 0.12f), new(2093f, 0.15f, 0.45f),
	];

	/// <summary>
	///     The NEW PB stamp after its thud: a bell ring, two notes like the summary's chime but longer, then a
	///     sparkle of high notes running up over it.
	/// </summary>
	private static readonly Tone[] _personalBestNotes =
	[
		new(1567.98f, 0.08f, 1.2f), new(2093f, 0.1f, 1.4f), new(2637.02f, 0.25f, 0.2f), new(3135.96f, 0.3f, 0.2f),
		new(3951.07f, 0.35f, 0.2f), new(4186.01f, 0.4f, 0.6f), new(5274.04f, 0.45f, 0.5f),
	];

	/// <summary>A medal counted in on the level summary: two high bell notes, a ring rather than a fanfare.</summary>
	private static readonly Tone[] _chimeNotes = [new(1567.98f, 0f, 0.7f), new(2093f, 0.04f, 0.9f)];

	/// <summary>A vote to skip the level: one short wooden tap.</summary>
	private static readonly Tone[] _voteCastNotes = [new(1174.66f, 0f, 0.14f)];

	/// <summary>The vote passed: the tap twice, then a fifth up that rings.</summary>
	private static readonly Tone[] _votePassedNotes =
	[
		new(1174.66f, 0f, 0.12f), new(1174.66f, 0.1f, 0.12f), new(1760f, 0.2f, 0.6f),
	];

	/// <summary>The opponent of a duel took a medal: a quick step up and a longer one back down, so it never sounds like your own.</summary>
	private static readonly Tone[] _rivalMedalNotes =
	[
		new(587.33f, 0f, 0.14f), new(698.46f, 0.12f, 0.14f), new(466.16f, 0.26f, 0.5f),
	];

	/// <summary>One more medal and the opponent has the duel: the same two notes knocking three times.</summary>
	private static readonly Tone[] _rivalMatchPointNotes =
	[
		new(740f, 0f, 0.12f), new(622.25f, 0.12f, 0.16f), new(740f, 0.36f, 0.12f), new(622.25f, 0.48f, 0.16f),
		new(740f, 0.72f, 0.12f), new(622.25f, 0.84f, 0.5f),
	];

	/// <summary>The opponent has no life left: four light notes up, good news.</summary>
	private static readonly Tone[] _rivalOutNotes =
	[
		new(523.25f, 0f, 0.14f), new(659.25f, 0.1f, 0.14f), new(784f, 0.2f, 0.14f), new(1046.5f, 0.3f, 0.6f),
	];

	/// <summary>The run clock turning yellow: two soft notes down.</summary>
	private static readonly Tone[] _clockLowNotes = [new(784f, 0f, 0.18f), new(659.25f, 0.16f, 0.3f)];

	/// <summary>The next penalty skip would end the run: three notes down, more urgent than the yellow.</summary>
	private static readonly Tone[] _lastSkipNotes = [new(880f, 0f, 0.14f), new(698.46f, 0.15f, 0.14f), new(587.33f, 0.3f, 0.4f)];

	/// <summary>
	///     A window waits for an answer: a slow soft triad that rises and comes back to its middle note, so it stays open
	///     like a question.
	/// </summary>
	private static readonly Tone[] _questionNotes = [new(523.25f, 0f, 0.45f), new(784f, 0.17f, 0.45f), new(659.25f, 0.34f, 0.9f)];

	/// <summary>Half the start time gone: two calm notes up, news rather than a warning.</summary>
	private static readonly Tone[] _halfTimeNotes = [new(659.25f, 0f, 0.35f), new(880f, 0.14f, 0.6f)];

	/// <summary>The skip that ends the run: the sad trombone, four steps down and the last one held and wobbling.</summary>
	private static readonly Tone[] _criticalSkipNotes =
	[
		new(293.66f, 0f, 0.36f), new(277.18f, 0.4f, 0.36f), new(261.63f, 0.8f, 0.36f), new(246.94f, 1.2f, 1.3f),
	];

	/// <summary>Set while <see cref="Preview" /> plays a sound: it is heard even while it is switched off.</summary>
	private static bool _auditioning;

	/// <summary>Whether each part of the sound <see cref="Preview" /> played last is still heard.</summary>
	private static readonly List<Func<bool>> _auditioned = [];

	/// <summary>Where the Mythic reveal is playing, so a skip can stop it.</summary>
	private readonly List<Channel> _mythicChannels = [];

	/// <summary>What plays each sound, for <see cref="Preview" />.</summary>
	private readonly Dictionary<AthSound, Action> _previews;

	private FMOD.Sound _alert;

	private FMOD.Sound _author;

	/// <summary>The recorded countdown beep every lamp is played from.</summary>
	private FMOD.Sound _beep;

	private FMOD.Sound _chime;

	private FMOD.Sound _clockLow;

	private FMOD.Sound _clockPause;

	private FMOD.Sound _clockStart;

	private FMOD.Sound _clockStop;

	private FMOD.Sound _clockwork;

	private FMOD.Sound _commonReveal;

	/// <summary>Where the beeps are played, through <see cref="_softener" />.</summary>
	private ChannelGroup _countdown;

	/// <summary>When one of the last ten seconds was heard last. The next one is a second later.</summary>
	private float _countedAt = float.NegativeInfinity;

	private FMOD.Sound _criticalSkip;

	private FMOD.Sound _epicReveal;

	private FMOD.Sound _finalAttempt;

	/// <summary>Where overtime starts, through <see cref="_finaleSoftener" /> and <see cref="_finaleLimiter" />.</summary>
	private ChannelGroup _finale;

	private DSP _finaleLimiter;

	private DSP _finaleSoftener;

	private FMOD.Sound _freeSkip;

	private FMOD.Sound _gold;

	private FMOD.Sound _gong;

	private FMOD.Sound _halfTime;

	private FMOD.Sound _heart;

	private FMOD.Sound _lastSkip;

	private FMOD.Sound _legendaryDrums;

	private FMOD.Sound _legendaryReveal;

	/// <summary>Behind the reverb, so nothing in the valley clips.</summary>
	private DSP _limiter;

	/// <summary>The tones are made on the first beep rather than in the constructor.</summary>
	private bool _made;

	private FMOD.Sound _missed;

	private FMOD.Sound _mythicBrass;

	private FMOD.Sound _mythicChoir;

	private FMOD.Sound _mythicClimax;

	private FMOD.Sound _mythicLeft;

	private bool _mythicMade;

	/// <summary>The Mythic reveal's parts, made the first time it plays: it is long, and most runs never need it.</summary>
	private FMOD.Sound _mythicPedal;

	private FMOD.Sound _mythicRight;

	/// <summary>The Mythic reveal's music being composed off the main thread, started with the first sound.</summary>
	private Task<MythicWaves> _mythicWaves;

	private FMOD.Sound _personalBest;

	private FMOD.Sound _question;

	private FMOD.Sound _rareReveal;

	private DSP _reverb;

	private FMOD.Sound _rivalMatchPoint;

	private FMOD.Sound _rivalMedal;

	private FMOD.Sound _rivalOut;

	/// <summary>The low-pass that takes the rasp off the beep.</summary>
	private DSP _softener;

	private FMOD.Sound _stamp;

	private FMOD.Sound _targetSkip;

	private FMOD.Sound _tick;

	private FMOD.Sound _uncommonReveal;

	/// <summary>Where the snipe start is played, through <see cref="_reverb" />.</summary>
	private ChannelGroup _valley;

	private FMOD.Sound _voteCast;

	private FMOD.Sound _votePassed;

	private FMOD.Sound _warHorn;

	private FMOD.Sound _warning;

	public HudSounds()
	{
		_previews = new Dictionary<AthSound, Action>
		{
			[AthSound.CriticalSkip] = CriticalSkip,
			[AthSound.LastTenSeconds] = LastTenSeconds,
			[AthSound.LastMinute] = () => LastMinuteTick(true, 1f),
			[AthSound.Heartbeat] = () => Heartbeat(1f),
			[AthSound.FinalAttempt] = FinalAttempt,
			[AthSound.ClockClick] = PreviewClicks,
			[AthSound.MedalAlert] = Alert,
			[AthSound.MedalMissed] = Missed,
			[AthSound.TimeRunningLow] = LastSkip,
			[AthSound.MedalTight] = Warning,
			[AthSound.PenaltySkip] = PenaltySkip,
			[AthSound.FreeSkip] = FreeSkip,
			[AthSound.TargetSkip] = TargetSkip,
			[AthSound.HalfTime] = HalfTime,
			[AthSound.LowTime] = ClockLow,
			[AthSound.Overtime] = Overtime,
			[AthSound.GoldCollected] = Gold,
			[AthSound.AuthorCollected] = Author,
			[AthSound.StartLights] = StartLights,
			[AthSound.SummaryStamp] = Stamp,
			[AthSound.PersonalBest] = PersonalBest,
			[AthSound.SummaryChime] = Chime,
			[AthSound.SummaryTick] = Tick,
			[AthSound.SnipeStart] = SnipeStart,
			[AthSound.SnipeTick] = SnipeTick,
			[AthSound.VoteCast] = VoteCast,
			[AthSound.VotePassed] = VotePassed,
			[AthSound.RivalMedal] = RivalMedal,
			[AthSound.RivalMatchPoint] = RivalMatchPoint,
			[AthSound.RivalOut] = RivalOut,
			[AthSound.RecapAward] = () => Award(0),
			[AthSound.CommonReveal] = CommonReveal,
			[AthSound.UncommonReveal] = UncommonReveal,
			[AthSound.RareReveal] = RareReveal,
			[AthSound.EpicReveal] = EpicReveal,
			[AthSound.LegendaryReveal] = LegendaryReveal,
			[AthSound.MythicReveal] = MythicReveal,
			[AthSound.RunOver] = RunOver,
			[AthSound.Question] = Question,
			[AthSound.MenuHover] = MenuHover,
			[AthSound.MenuClick] = MenuClick,
			[AthSound.InvalidCode] = InvalidCode,
		};
	}

	/// <summary>Whether the sound <see cref="Preview" /> played last is still heard.</summary>
	public bool Previewing => _auditioned.Any(playing => playing());

	/// <summary>Whether the last ten seconds are being counted, which sound like the start lights.</summary>
	private bool CountsDown => Time.unscaledTime - _countedAt < _countSeconds;

	public void Alert()
	{
		Make();
		Play(AthSound.MedalAlert, _alert, default, _ownPitch, _warningVolume, _now);
	}

	public void Author()
	{
		Make();
		Play(AthSound.AuthorCollected, _author, default, _ownPitch, _medalVolume, _now);
	}

	/// <summary>One more highlight of the recap: the medal chime's cling, a semitone higher every time.</summary>
	public void Award(int step)
	{
		Make();
		Play(AthSound.RecapAward, _chime, default, Semitones(Mathf.Min(step, _awardTopStep)), _medalVolume, _now);
	}

	/// <summary>A medal counted in on the level summary.</summary>
	public void Chime()
	{
		Make();
		Play(AthSound.SummaryChime, _chime, default, _ownPitch, _medalVolume, _now);
	}

	public void ClockLow()
	{
		Make();
		Play(AthSound.LowTime, _clockLow, default, _ownPitch, _fullVolume, _now);
	}

	public void ClockPause()
	{
		Make();
		Play(AthSound.ClockClick, _clockPause, default, _ownPitch, _clickVolume, _now);
	}

	public void ClockStart()
	{
		Make();
		Play(AthSound.ClockClick, _clockStart, default, _ownPitch, _clickVolume, _now);
	}

	public void ClockStop()
	{
		Make();
		Play(AthSound.ClockClick, _clockStop, default, _ownPitch, _clickVolume, _now);
	}

	public void CommonReveal()
	{
		Make();
		Play(AthSound.CommonReveal, _commonReveal, default, _ownPitch, _medalVolume, _now);
	}

	public void CriticalSkip()
	{
		Make();
		Play(AthSound.CriticalSkip, _criticalSkip, default, _ownPitch, _fullVolume, _now);
	}

	public void Dispose()
	{
		Release(_beep);
		Release(_warHorn);
		Release(_author);
		Release(_gold);
		Release(_freeSkip);
		Release(_targetSkip);
		Release(_clockLow);
		Release(_clockwork);
		Release(_clockStart);
		Release(_clockStop);
		Release(_clockPause);
		Release(_finalAttempt);
		Release(_heart);
		Release(_lastSkip);
		Release(_halfTime);
		Release(_question);
		Release(_criticalSkip);
		Release(_stamp);
		Release(_personalBest);
		Release(_chime);
		Release(_tick);
		Release(_voteCast);
		Release(_votePassed);
		Release(_rivalMedal);
		Release(_rivalMatchPoint);
		Release(_rivalOut);
		Release(_warning);
		Release(_alert);
		Release(_missed);
		Release(_gong);
		Release(_mythicPedal);
		Release(_mythicBrass);
		Release(_mythicChoir);
		Release(_mythicLeft);
		Release(_mythicRight);
		Release(_mythicClimax);
		Release(_commonReveal);
		Release(_uncommonReveal);
		Release(_rareReveal);
		Release(_epicReveal);
		Release(_legendaryDrums);
		Release(_legendaryReveal);
		Release(_countdown, _softener);
		Release(_finale, _finaleSoftener);
		Release(_finaleLimiter);
		Release(_valley, _reverb);
		Release(_limiter);

		_beep = default;
		_warHorn = default;
		_author = default;
		_gold = default;
		_freeSkip = default;
		_targetSkip = default;
		_clockLow = default;
		_clockwork = default;
		_clockStart = default;
		_clockStop = default;
		_clockPause = default;
		_finalAttempt = default;
		_heart = default;
		_lastSkip = default;
		_halfTime = default;
		_question = default;
		_criticalSkip = default;
		_countdown = default;
		_softener = default;
		_finale = default;
		_finaleSoftener = default;
		_finaleLimiter = default;
		_valley = default;
		_reverb = default;
		_limiter = default;
		_stamp = default;
		_personalBest = default;
		_chime = default;
		_tick = default;
		_voteCast = default;
		_votePassed = default;
		_rivalMedal = default;
		_rivalMatchPoint = default;
		_rivalOut = default;
		_warning = default;
		_alert = default;
		_missed = default;
		_gong = default;
		_mythicPedal = default;
		_mythicBrass = default;
		_mythicChoir = default;
		_mythicLeft = default;
		_mythicRight = default;
		_mythicClimax = default;
		_mythicMade = false;
		_commonReveal = default;
		_uncommonReveal = default;
		_rareReveal = default;
		_epicReveal = default;
		_legendaryDrums = default;
		_legendaryReveal = default;
	}

	public void EpicReveal()
	{
		Make();
		Play(AthSound.EpicReveal, _epicReveal, default, _ownPitch, _fullVolume, _now);
	}

	/// <summary>The attempt's number turned red at the amber light. Between that light's beep and the green one's.</summary>
	public void FinalAttempt()
	{
		Make();
		Play(AthSound.FinalAttempt, _finalAttempt, default, _ownPitch, _finalAttemptVolume, _afterLampSeconds);
	}

	/// <summary>A skip that cost nothing: on the skip medal, with a free skip, or without a clock.</summary>
	public void FreeSkip()
	{
		Make();
		Play(AthSound.FreeSkip, _freeSkip, default, _ownPitch, _medalVolume, _now);
	}

	/// <summary>The start's release: the beep one step higher, the way Trackmania counts. Silent during the last ten seconds.</summary>
	public void Go()
	{
		if (CountsDown)
		{
			return;
		}

		Make();
		Play(AthSound.StartLights, _beep, _countdown, GoPitch(), _fullVolume, _now);
	}

	public void Gold()
	{
		Make();
		Play(AthSound.GoldCollected, _gold, default, _ownPitch, _medalVolume, _now);
	}

	public void HalfTime()
	{
		Make();
		Play(AthSound.HalfTime, _halfTime, default, _ownPitch, _fullVolume, _now);
	}

	/// <summary>One beat of the heart through overtime, louder as <paramref name="closeness" /> goes from 0 to 1, none left.</summary>
	public void Heartbeat(float closeness)
	{
		Make();
		Play(AthSound.Heartbeat, _heart, default, _ownPitch, _heartVolume * Mathf.Lerp(_heartStart, 1f, closeness), _now);
	}

	/// <summary>Paste Code found no rule code: the same crash sound, at the camera too.</summary>
	public void InvalidCode()
	{
		Camera camera = Camera.main;

		if (camera == null)
		{
			return;
		}

		PlayGame(AthSound.InvalidCode, AudioEvents.Blarghl.Path, camera.transform);
	}

	/// <summary>A red or amber start lamp: the beep on its own, one note. Silent during the last ten seconds.</summary>
	public void Lamp()
	{
		if (CountsDown)
		{
			return;
		}

		Make();
		Play(AthSound.StartLights, _beep, _countdown, Root(), _fullVolume, _now);
	}

	/// <summary>
	///     One tick of the last minute's clockwork, the one on a whole second louder and lower. It grows from barely
	///     there to its full volume as <paramref name="closeness" /> goes from 0, a minute left, to 1, none left.
	/// </summary>
	public void LastMinuteTick(bool wholeSecond, float closeness)
	{
		float volume = _clockworkVolume * Mathf.Lerp(_clockworkStart, 1f, closeness);

		Make();
		Play(
			AthSound.LastMinute,
			_clockwork,
			default,
			wholeSecond ? _secondTickPitch : _ownPitch,
			wholeSecond ? volume : volume * _quarterTickShare,
			_now
		);
	}

	public void LastSkip()
	{
		Make();
		Play(AthSound.TimeRunningLow, _lastSkip, default, _ownPitch, _fullVolume, _now);
	}

	/// <summary>One of the run clock's last ten seconds: the start lamp's beep.</summary>
	public void LastTenSeconds()
	{
		Make();
		Play(AthSound.LastTenSeconds, _beep, _countdown, Root(), _fullVolume, _now);

		if (Volume(AthSound.LastTenSeconds) <= 0f)
		{
			return;
		}

		_countedAt = Time.unscaledTime;
	}

	/// <summary>
	///     A Legendary tier coming up in the recap: a trumpet fanfare over timpani, a roll and a cymbal crash, the
	///     game's own kazoos quietly behind it. The kazoos are sounds in the world, so they play at the camera, where
	///     the listener is - without one, there are none.
	/// </summary>
	public void LegendaryReveal()
	{
		Make();
		Play(AthSound.LegendaryReveal, _legendaryReveal, default, _ownPitch, _trumpetVolume, _now);
		Play(AthSound.LegendaryReveal, _legendaryDrums, default, _ownPitch, _fullVolume, _now);

		Camera camera = Camera.main;

		if (camera == null)
		{
			return;
		}

		Plugin.Instance.StartCoroutine(PlayFanfare(camera.transform));
	}

	/// <summary>The game's own menu click, for a widget of ATH's menus.</summary>
	public void MenuClick()
	{
		PlayGame(AthSound.MenuClick, AudioEvents.MenuClick.Path, null);
	}

	/// <summary>The game's own menu hover, for a widget of ATH's menus.</summary>
	public void MenuHover()
	{
		PlayGame(AthSound.MenuHover, AudioEvents.MenuHover1.Path, null);
	}

	public void Missed()
	{
		Make();
		Play(AthSound.MedalMissed, _missed, default, _ownPitch, _warningVolume, _now);
	}

	/// <summary>
	///     A Mythic tier coming up in the recap: the opening of "Also sprach Zarathustra", climax at
	///     <see cref="MythicClimaxSeconds" />.
	/// </summary>
	public void MythicReveal()
	{
		Make();
		MakeMythic();
		StopMythic();
		_mythicChannels.Add(Play(AthSound.MythicReveal, _mythicPedal, default, _ownPitch, _pedalVolume, _now));
		_mythicChannels.Add(Play(AthSound.MythicReveal, _mythicBrass, default, _ownPitch, _trumpetVolume, _now));
		_mythicChannels.Add(Play(AthSound.MythicReveal, _mythicChoir, default, _ownPitch, _choirVolume, _now));
		_mythicChannels.Add(Play(AthSound.MythicReveal, _mythicLeft, default, _ownPitch, _fullVolume, _now, -_timpaniPan));
		_mythicChannels.Add(Play(AthSound.MythicReveal, _mythicRight, default, _ownPitch, _fullVolume, _now, _timpaniPan));
		_mythicChannels.Add(Play(AthSound.MythicReveal, _mythicClimax, default, _ownPitch, _fullVolume, _now));
	}

	/// <summary>The clock ran out mid-attempt: a low gong, and two war horns over it, slow and dark.</summary>
	public void Overtime()
	{
		Make();
		Play(AthSound.Overtime, _gong, _finale, _ownPitch, _gongVolume, _now);
		OvertimeHorn(_overtimeHornSemitones);
		OvertimeHorn(_deepHornSemitones);
	}

	/// <summary>
	///     A penalty skip: the game's own sound for a soapbox driver losing their head. It is a sound in the world,
	///     so it is played at the camera, where the listener is.
	/// </summary>
	public void PenaltySkip()
	{
		Camera camera = Camera.main;

		if (camera == null)
		{
			return;
		}

		PlayGame(AthSound.PenaltySkip, AudioEvents.Blarghl.Path, camera.transform);
	}

	/// <summary>The NEW PB stamp landing on the recap.</summary>
	public void PersonalBest()
	{
		Make();
		Play(AthSound.PersonalBest, _personalBest, default, _ownPitch, _stampVolume, _now);
	}

	/// <summary>
	///     Makes every sound ahead of time, on the first scene the game loads, so the first one to play does not stall
	///     the frame it plays in. The Mythic reveal's long music is composed off the main thread from here.
	/// </summary>
	public void Prepare()
	{
		Make();
	}

	/// <summary>Hands the Mythic reveal's music to FMOD before it plays, for a recap that will reveal one.</summary>
	public void PrepareMythic()
	{
		Make();
		MakeMythic();
	}

	/// <summary>The sound the way the hunt plays it, at its volume even while it is switched off, to hear it in the settings.</summary>
	public void Preview(AthSound sound)
	{
		_auditioned.Clear();
		_auditioning = true;

		try
		{
			_previews[sound]();
		}
		finally
		{
			_auditioning = false;
		}
	}

	public void Question()
	{
		Make();
		Play(AthSound.Question, _question, default, _ownPitch, _medalVolume, _now);
	}

	public void RareReveal()
	{
		Make();
		Play(AthSound.RareReveal, _rareReveal, default, _ownPitch, _medalVolume, _now);
	}

	/// <summary>The opponent of a duel is one medal away from winning it.</summary>
	public void RivalMatchPoint()
	{
		Make();
		Play(AthSound.RivalMatchPoint, _rivalMatchPoint, default, _ownPitch, _fullVolume, _now);
	}

	/// <summary>The opponent of a duel took a medal.</summary>
	public void RivalMedal()
	{
		Make();
		Play(AthSound.RivalMedal, _rivalMedal, default, _ownPitch, _fullVolume, _now);
	}

	/// <summary>The opponent of a duel has no life left.</summary>
	public void RivalOut()
	{
		Make();
		Play(AthSound.RivalOut, _rivalOut, default, _ownPitch, _fullVolume, _now);
	}

	/// <summary>The run is over: the game's own jingle for finding a gift.</summary>
	public void RunOver()
	{
		PlayGame(AthSound.RunOver, AudioEvents.FoundGift.Path, null);
	}

	/// <summary>Someone in a multiplayer hunt is the first with the medal: now it can be sniped.</summary>
	public void SnipeStart()
	{
		Make();
		ShipHorn();
		WarHorn();
	}

	/// <summary>One of the last ten seconds of a snipe window: the summary's tick.</summary>
	public void SnipeTick()
	{
		Make();
		Play(AthSound.SnipeTick, _tick, default, _ownPitch, _tickVolume, _now);
	}

	/// <summary>The stamp with how the level ended landing on the level summary.</summary>
	public void Stamp()
	{
		Make();
		Play(AthSound.SummaryStamp, _stamp, default, _ownPitch, _stampVolume, _now);
	}

	/// <summary>Stops the Mythic reveal, for a recap skipped or closed while it plays.</summary>
	public void StopMythic()
	{
		foreach (Channel channel in _mythicChannels.Where(channel => channel.hasHandle()))
		{
			channel.stop();
		}

		_mythicChannels.Clear();
	}

	/// <summary>Moving on from a level whose target was taken.</summary>
	public void TargetSkip()
	{
		Make();
		Play(AthSound.TargetSkip, _targetSkip, default, _ownPitch, _medalVolume, _now);
	}

	/// <summary>The clock counting on the level summary.</summary>
	public void Tick()
	{
		Make();
		Play(AthSound.SummaryTick, _tick, default, _ownPitch, _tickVolume, _now);
	}

	public void UncommonReveal()
	{
		Make();
		Play(AthSound.UncommonReveal, _uncommonReveal, default, _ownPitch, _medalVolume, _now);
	}

	/// <summary>Someone voted to skip the level.</summary>
	public void VoteCast()
	{
		Make();
		Play(AthSound.VoteCast, _voteCast, default, _ownPitch, _medalVolume, _now);
	}

	/// <summary>The lobby voted the level away.</summary>
	public void VotePassed()
	{
		Make();
		Play(AthSound.VotePassed, _votePassed, default, _ownPitch, _medalVolume, _now);
	}

	public void Warning()
	{
		Make();
		Play(AthSound.MedalTight, _warning, default, _ownPitch, _warningVolume, _now);
	}

	private static void Add(float[] wave, Tone note)
	{
		int start = Mathf.RoundToInt(note.Start * _sampleRate);
		int samples = Mathf.Min(Mathf.CeilToInt(note.Seconds * _sampleRate), wave.Length - start);

		for (int i = 0; i < samples; i++)
		{
			float t = (float)i / _sampleRate;

			wave[start + i] += Wave(note.Frequency, t) * Envelope(t, note.Seconds);
		}
	}

	private static void AddChoir(float[] wave, Tone note)
	{
		float[] cycle = KazooCycle(note.Frequency);

		for (int singer = 0; singer < _choirCents.Length; singer++)
		{
			AddKazoo(wave, note, cycle, singer);
		}
	}

	/// <summary>A cymbal crash: noise with its low end taken off, dying away slowly.</summary>
	private static void AddCymbal(float[] wave, float at)
	{
		Random random = new(_cymbalSeed);
		int start = Mathf.RoundToInt(at * _sampleRate);
		float last = 0f;

		for (int i = start; i < wave.Length; i++)
		{
			float t = (float)(i - start) / _sampleRate;
			float noise = (float)random.NextDouble() * 2f - 1f;

			wave[i] += _cymbalLoudness * (noise - last) * Mathf.Exp(-t * _cymbalDecay);
			last = noise;
		}
	}

	/// <summary>The phase is summed step by step, because the wobble keeps moving the pitch.</summary>
	private static void AddHorn(float[] wave, Tone note)
	{
		int start = Mathf.RoundToInt(note.Start * _sampleRate);
		int samples = Mathf.Min(Mathf.CeilToInt(note.Seconds * _sampleRate), wave.Length - start);
		float position = 0f;

		for (int i = 0; i < samples; i++)
		{
			float t = (float)i / _sampleRate;

			position = (position + note.Frequency * Wobble(t) / _sampleRate) % 1f;
			wave[start + i] += _brassCycle[(int)(position * _cycleSamples)] * Swell(t, note.Seconds);
		}
	}

	/// <summary>One singer's note: it scoops up into the pitch, then wobbles around it at a speed of its own.</summary>
	private static void AddKazoo(float[] wave, Tone note, float[] cycle, int singer)
	{
		int start = Mathf.RoundToInt(note.Start * _sampleRate);
		int samples = Mathf.Min(Mathf.CeilToInt(note.Seconds * _sampleRate), wave.Length - start);
		float frequency = note.Frequency * Mathf.Pow(2f, _choirCents[singer] / 1200f);
		float vibrato = _kazooVibratoHz + singer * 0.3f;
		float position = 0f;

		for (int i = 0; i < samples; i++)
		{
			float t = (float)i / _sampleRate;
			float scoop = Mathf.Lerp(_kazooScoop, 1f, Mathf.Clamp01(t / _kazooScoopSeconds));
			float wobble = 1f + _kazooVibratoDepth * Mathf.Sin(2f * Mathf.PI * vibrato * t + singer * 1.7f);

			position = (position + frequency * scoop * wobble / _sampleRate) % 1f;
			wave[start + i] += cycle[(int)(position * _cycleSamples)] * Swell(t, note.Seconds);
		}
	}

	private static void AddKnock(float[] wave, Tone knock, Random random)
	{
		int start = Mathf.RoundToInt(knock.Start * _sampleRate);
		int end = Mathf.Min(wave.Length, start + Mathf.RoundToInt(knock.Seconds * _sampleRate));
		float scrape = 0f;

		for (int i = start; i < end; i++)
		{
			float t = (float)(i - start) / _sampleRate;
			float noise = (float)random.NextDouble() * 2f - 1f;
			float ring = Mathf.Sin(2f * Mathf.PI * knock.Frequency * t) * Mathf.Exp(-t / knock.Seconds * _clickDecay);

			scrape = Mathf.Lerp(noise, scrape, _scrapeDullness);
			wave[i] += ring + scrape * _scrapeLoudness * Mathf.Exp(-t * _scrapeDecay);
		}
	}

	private static void AddPip(float[] wave, Tone pip)
	{
		int start = Mathf.RoundToInt(pip.Start * _sampleRate);
		int samples = Mathf.Min(Mathf.CeilToInt(pip.Seconds * _sampleRate), wave.Length - start);

		for (int i = 0; i < samples; i++)
		{
			float t = (float)i / _sampleRate;

			wave[start + i] += PipWave(pip.Frequency, t) * Gate(t, pip.Seconds);
		}
	}

	private static void AddRollAndCrash(float[] wave, float at)
	{
		int hits = Mathf.RoundToInt(_climaxRollSeconds / _rollGap);
		float rollStart = at - _climaxRollSeconds;

		for (int hit = 0; hit < hits; hit++)
		{
			AddTimpani(wave, rollStart + hit * _rollGap, _highTimpaniHz, Mathf.Lerp(0.15f, 0.7f, (float)hit / hits));
		}

		AddTimpani(wave, at, _highTimpaniHz, 1f);
		AddTimpani(wave, at, _lowTimpaniHz, 1f);
		AddCymbal(wave, at);
	}

	/// <summary>A low note that drops as it is struck, with enough overtones to be heard on small speakers.</summary>
	private static void AddThump(float[] wave, float at, float frequency, float loudness)
	{
		int start = Mathf.RoundToInt(at * _sampleRate);

		for (int i = start; i < wave.Length; i++)
		{
			float t = (float)(i - start) / _sampleRate;
			float phase = 2f * Mathf.PI * frequency * (t + 0.02f * (1f - Mathf.Exp(-t * 40f)));
			float body = Mathf.Sin(phase) + 0.45f * Mathf.Sin(phase * 2f) + 0.2f * Mathf.Sin(phase * 3f);
			float swell = Mathf.Clamp01(t / _attackSeconds);

			wave[i] += body * swell * Mathf.Exp(-t * _thumpDecay) * loudness * 0.6f;
		}
	}

	/// <summary>One timpani hit: a low note with the drum's own uneven overtones, a touch sharp as it is struck.</summary>
	private static void AddTimpani(float[] wave, float at, float frequency, float loudness)
	{
		int start = Mathf.RoundToInt(at * _sampleRate);
		int samples = Mathf.Min(Mathf.CeilToInt(_timpaniSeconds * _sampleRate), wave.Length - start);

		for (int i = 0; i < samples; i++)
		{
			float t = (float)i / _sampleRate;
			float phase = 2f * Mathf.PI * frequency * (1f + 0.04f * Mathf.Exp(-t * 20f)) * t;
			float body = Mathf.Sin(phase) + 0.5f * Mathf.Sin(phase * 1.5f) + 0.25f * Mathf.Sin(phase * 1.98f);

			wave[start + i] += loudness * body * Mathf.Exp(-t * _timpaniDecay) * Mathf.Clamp01(t / _attackSeconds);
		}
	}

	private static void AddTimpaniTurns(float[] wave, float start, int first, float frequency)
	{
		for (int hit = first; hit < _timpaniHits.Length; hit += 2)
		{
			AddTimpani(wave, start + _timpaniHits[hit], frequency, Mathf.Lerp(0.6f, 1f, (float)hit / _timpaniHits.Length));
		}
	}

	/// <summary>Remembers how to tell whether a part of the sound being previewed is still heard.</summary>
	private static void Audition(Func<bool> playing)
	{
		if (!_auditioning)
		{
			return;
		}

		_auditioned.Add(playing);
	}

	private static float Brass(float phase)
	{
		return Partials(phase, _brassPartials);
	}

	private static float[] BrassCycle()
	{
		float[] cycle = new float[_cycleSamples];

		for (int i = 0; i < _cycleSamples; i++)
		{
			cycle[i] = Brass(2f * Mathf.PI * i / _cycleSamples);
		}

		return cycle;
	}

	private static IEnumerable<Tone> Chord(IEnumerable<float> notes, float start, float seconds)
	{
		return notes.Select(frequency => new Tone(frequency, start, seconds));
	}

	/// <summary>
	///     The chord of each phrase: major turning minor, then minor turning major, then G major climbing into the
	///     climax's C major an octave higher, held, and struck once more on the last hit.
	/// </summary>
	private static Tone[] ChordNotes()
	{
		float first = _phraseStarts[0] + _chordAt;
		float second = _phraseStarts[1] + _chordAt;
		float third = _phraseStarts[2] + _chordAt;
		IEnumerable<float> climax = _chordRoot.Concat(_majorThirds).Concat(_highOctave).ToList();

		return Chord(_chordRoot.Concat(_majorThirds), first, 0.5f)
			.Concat(Chord(_chordRoot.Concat(_minorThirds), first + 0.5f, 1.6f))
			.Concat(Chord(_chordRoot.Concat(_minorThirds), second, 0.5f))
			.Concat(Chord(_chordRoot.Concat(_majorThirds), second + 0.5f, 1.6f))
			.Concat(Chord(_dominant, third, MythicClimaxSeconds - third))
			.Concat(Chord(climax, MythicClimaxSeconds, MythicFinalHitSeconds - MythicClimaxSeconds))
			.Concat(Chord(climax, MythicFinalHitSeconds, _mythicSeconds - MythicFinalHitSeconds - 1f))
			.ToArray();
	}

	/// <summary>Knocks on a small case: a dull scrape and a short low ring, nothing that sounds like a note.</summary>
	private static float[] ClickWave(Tone[] knocks)
	{
		Tone last = knocks[knocks.Length - 1];
		float[] wave = new float[Mathf.CeilToInt(_sampleRate * (last.Start + last.Seconds))];
		Random random = new(_knockSeed);

		foreach (Tone knock in knocks)
		{
			AddKnock(wave, knock, random);
		}

		return wave;
	}

	/// <summary>
	///     The climax and the finale: a timpani roll growing into each, then a big hit and a cymbal crash on it - the
	///     climax the cards come on, and the last hit of the finale.
	/// </summary>
	private static float[] ClimaxWave()
	{
		float[] wave = new float[Mathf.CeilToInt(_sampleRate * _mythicSeconds)];

		AddRollAndCrash(wave, MythicClimaxSeconds);
		AddRollAndCrash(wave, MythicFinalHitSeconds);

		return wave;
	}

	/// <summary>Notes that ring out like a struck bell.</summary>
	private static FMOD.Sound Clip(Tone[] notes)
	{
		float[] wave = new float[Samples(notes)];

		Mix(wave, notes);

		return Clip(wave);
	}

	/// <summary>
	///     Raw PCM handed to FMOD as if it were a file in memory: no header, no decoding, and
	///     <see
	///         cref="FMOD.CREATESOUNDEXINFO" />
	///     saying what the bytes are instead.
	/// </summary>
	private static FMOD.Sound Clip(float[] wave)
	{
		byte[] pcm = Pcm(wave);

		CREATESOUNDEXINFO info = new()
		{
			cbsize = Marshal.SizeOf(typeof(CREATESOUNDEXINFO)),
			length = (uint)pcm.Length,
			numchannels = _channels,
			defaultfrequency = _sampleRate,
			format = SOUND_FORMAT.PCMFLOAT,
		};

		MODE mode = MODE.OPENMEMORY | MODE.OPENRAW | MODE.CREATESAMPLE | MODE.LOOP_OFF;

		RESULT result = RuntimeManager.CoreSystem.createSound(pcm, mode, ref info, out FMOD.Sound sound);

		if (result == RESULT.OK)
		{
			return sound;
		}

		Logger.LogWarning($"HudSounds: FMOD would not take the tone ({result}), the ticker stays silent.");

		return default;
	}

	/// <summary>Every part of the Mythic reveal's music, normalized. Pure math, so it can run off the main thread.</summary>
	private static MythicWaves ComposeMythic()
	{
		MythicWaves waves = new(
			PedalWave(),
			HornWave(TrumpetNotes().Concat(ChordNotes()).ToArray()),
			KazooWave(ChordNotes()),
			TimpaniWave(0, _lowTimpaniHz),
			TimpaniWave(1, _highTimpaniHz),
			ClimaxWave()
		);

		Normalize(waves.Pedal);
		Normalize(waves.Brass);
		Normalize(waves.Choir);
		Normalize(waves.Left);
		Normalize(waves.Right);
		Normalize(waves.Climax);

		return waves;
	}

	/// <summary>Holds a channel back by its delay on FMOD's own clock, so a phrase keeps its rhythm.</summary>
	private static void Delay(Channel channel, float seconds)
	{
		if (seconds <= 0f)
		{
			return;
		}

		RuntimeManager.CoreSystem.getSoftwareFormat(out int sampleRate, out _, out _);
		channel.getDSPClock(out _, out ulong parentClock);
		channel.setDelay(parentClock + (ulong)(seconds * sampleRate), 0, false);
	}

	private static float Envelope(float t, float seconds)
	{
		if (t < _attackSeconds)
		{
			return t / _attackSeconds;
		}

		return Mathf.Exp(-_decayRate * (t - _attackSeconds) / seconds);
	}

	/// <summary>Fades the channel to silence between two moments, in seconds from now.</summary>
	private static void FadeOut(Channel channel, float from, float to)
	{
		RuntimeManager.CoreSystem.getSoftwareFormat(out int sampleRate, out _, out _);
		channel.getDSPClock(out _, out ulong parentClock);
		channel.addFadePoint(parentClock + (ulong)(from * sampleRate), 1f);
		channel.addFadePoint(parentClock + (ulong)(to * sampleRate), 0f);
	}

	/// <summary>
	///     The Legendary fanfare's drums: a hit, a roll that swells up to the last chord, and a hit with a crash on
	///     it.
	/// </summary>
	private static FMOD.Sound FanfareDrums()
	{
		float[] wave = new float[Mathf.CeilToInt(_sampleRate * _fanfareDrumsSeconds)];

		AddTimpani(wave, 0f, _fanfareTimpaniHz, 1f);

		for (int hit = 0; hit < _fanfareRollHits; hit++)
		{
			AddTimpani(
				wave,
				_fanfareRollStart + hit * _rollGap,
				_fanfareTimpaniHz,
				Mathf.Lerp(0.25f, 0.8f, (float)hit / _fanfareRollHits)
			);
		}

		AddTimpani(wave, _fanfareCrashAt, _fanfareTimpaniHz, 1f);
		AddCymbal(wave, _fanfareCrashAt);

		return Clip(wave);
	}

	/// <summary>Full volume for the whole pip, with a short fade at each end instead of a bell's decay.</summary>
	private static float Gate(float t, float seconds)
	{
		return Mathf.Clamp01(Mathf.Min(t, seconds - t) / _pipFadeSeconds);
	}

	/// <summary>The green beep: the lamps' beep moved up by the Start Light Go Step setting.</summary>
	private static float GoPitch()
	{
		return Root() * Semitones(Plugin.Instance.MyConfig.StartLightGoStep.Value);
	}

	private static float GongAt(float t)
	{
		float sum = 0f;

		foreach ((float ratio, float loudness) in _gongPartials)
		{
			float hertz = _gongHz * ratio;
			float shimmer = _gongShimmer * Mathf.Sin(2f * Mathf.PI * (hertz + _gongShimmerHz) * t);
			float ring = Mathf.Sin(2f * Mathf.PI * hertz * t) + shimmer;

			sum += ring * loudness * Mathf.Exp(-t * _gongDecay * ratio);
		}

		return sum;
	}

	/// <summary>A soft gong: a low note with uneven overtones that fade before it does.</summary>
	private static float[] GongWave()
	{
		float[] wave = new float[Mathf.CeilToInt(_sampleRate * _gongSeconds)];

		for (int i = 0; i < wave.Length; i++)
		{
			float t = (float)i / _sampleRate;

			wave[i] = GongAt(t) * Mathf.Clamp01(t / _gongAttack) * Mathf.Clamp01((_gongSeconds - t) * 2f);
		}

		return wave;
	}

	/// <summary>A heart's two thumps, lub and dub.</summary>
	private static float[] HeartWave()
	{
		float[] wave = new float[Mathf.CeilToInt(_sampleRate * _heartSeconds)];

		AddThump(wave, 0f, _firstThumpHz, 1f);
		AddThump(wave, _secondThumpAt, _secondThumpHz, _secondThumpShare);

		return wave;
	}

	/// <summary>Notes held like on a horn: they swell in, stay, and stop, instead of dying away like a bell.</summary>
	private static FMOD.Sound Horn(Tone[] notes)
	{
		return Clip(HornWave(notes));
	}

	/// <summary>The ship horn's note, started but paused.</summary>
	private static EventInstance HornNote(float volume, Transform at)
	{
		EventInstance note = RuntimeManager.CreateInstance(AudioEvents.BootHornBase.Path);

		Place(note, at);
		note.setVolume(volume);
		note.setPitch(Semitones(_shipHornSemitones));
		note.setPaused(true);
		note.start();

		return note;
	}

	private static float[] HornWave(Tone[] notes)
	{
		float[] wave = new float[Samples(notes)];

		foreach (Tone note in notes)
		{
			AddHorn(wave, note);
		}

		return wave;
	}

	/// <summary>A channel held back by its delay counts as playing.</summary>
	private static bool IsPlaying(Channel channel)
	{
		return channel.isPlaying(out bool playing) == RESULT.OK && playing;
	}

	private static bool IsPlaying(EventInstance instance)
	{
		return instance.getPlaybackState(out PLAYBACK_STATE state) == RESULT.OK && state != PLAYBACK_STATE.STOPPED;
	}

	/// <summary>
	///     One cycle of a kazoo's buzz on this note: a bright sawtooth, loudest where the membrane hums, clipped so
	///     it rasps.
	/// </summary>
	private static float[] KazooCycle(float frequency)
	{
		float[] weights = KazooWeights(frequency);
		float[] cycle = new float[_cycleSamples];

		for (int i = 0; i < _cycleSamples; i++)
		{
			float buzz = Partials(2f * Mathf.PI * i / _cycleSamples, weights);

			cycle[i] = (float)Math.Tanh(_kazooDrive * buzz);
		}

		return cycle;
	}

	private static float[] KazooWave(Tone[] notes)
	{
		float[] wave = new float[Samples(notes)];

		foreach (Tone note in notes)
		{
			AddChoir(wave, note);
		}

		return wave;
	}

	/// <summary>Each harmonic's share: falling like a sawtooth's, lifted around the formant, none above hearing.</summary>
	private static float[] KazooWeights(float frequency)
	{
		int count = Mathf.Min(_kazooHarmonics, Mathf.FloorToInt(_sampleRate * 0.4f / frequency));
		float[] weights = new float[count];

		for (int harmonic = 0; harmonic < count; harmonic++)
		{
			float hz = frequency * (harmonic + 1);
			float off = (hz - _kazooFormantHz) / _kazooFormantWidthHz;

			weights[harmonic] = (1f + 2f * Mathf.Exp(-off * off)) / (harmonic + 1);
		}

		return weights;
	}

	/// <summary>Keeps whatever plays in the group from clipping, however loud it is.</summary>
	private static DSP Limit(ChannelGroup group)
	{
		if (RuntimeManager.CoreSystem.createDSPByType(DSP_TYPE.LIMITER, out DSP limiter) != RESULT.OK)
		{
			Logger.LogWarning("HudSounds: FMOD would not make the limiter, the war horn may crackle.");

			return default;
		}

		limiter.setParameterFloat((int)DSP_LIMITER.CEILING, _limiterDecibels);
		limiter.setParameterFloat((int)DSP_LIMITER.RELEASETIME, _limiterReleaseMs);
		group.addDSP(0, limiter);

		return limiter;
	}

	/// <summary>Cuts off the top end of whatever plays in the group.</summary>
	private static DSP LowPass(ChannelGroup group)
	{
		if (RuntimeManager.CoreSystem.createDSPByType(DSP_TYPE.LOWPASS_SIMPLE, out DSP softener) != RESULT.OK)
		{
			Logger.LogWarning("HudSounds: FMOD would not make the low-pass, what it softens plays as it is.");

			return default;
		}

		softener.setParameterFloat((int)DSP_LOWPASS_SIMPLE.CUTOFF, _softenHz);
		group.addDSP(0, softener);

		return softener;
	}

	private static void Mix(float[] wave, Tone[] notes)
	{
		foreach (Tone note in notes)
		{
			Add(wave, note);
		}
	}

	private static void Normalize(float[] wave)
	{
		float peak = Peak(wave);

		if (peak <= 0f)
		{
			return;
		}

		Scale(wave, _headroom / peak);
	}

	private static float Partials(float phase, float[] weights)
	{
		float sum = 0f;

		for (int partial = 0; partial < weights.Length; partial++)
		{
			sum += weights[partial] * Mathf.Sin(phase * (partial + 1));
		}

		return sum;
	}

	private static byte[] Pcm(float[] wave)
	{
		Normalize(wave);

		byte[] pcm = new byte[wave.Length * sizeof(float)];

		Buffer.BlockCopy(wave, 0, pcm, 0, pcm.Length);

		return pcm;
	}

	private static float Peak(float[] wave)
	{
		float peak = 0f;

		foreach (float sample in wave)
		{
			peak = Mathf.Max(peak, Mathf.Abs(sample));
		}

		return peak;
	}

	/// <summary>The organ's low C and its octaves, swelling in from silence, held, and dying away at the end.</summary>
	private static float[] PedalWave()
	{
		float[] wave = new float[Mathf.CeilToInt(_sampleRate * _mythicSeconds)];

		for (int i = 0; i < wave.Length; i++)
		{
			float t = (float)i / _sampleRate;
			float phase = 2f * Mathf.PI * _pedalHz * t;
			float swell = Mathf.Clamp01(Mathf.Min(t / _pedalSwellSeconds, (_mythicSeconds - t) / _pedalReleaseSeconds));

			wave[i] = swell * (Mathf.Sin(phase) + 0.7f * Mathf.Sin(phase * 2f) + 0.4f * Mathf.Sin(phase * 4f));
		}

		return wave;
	}

	/// <summary>The phase is summed step by step, because the thud keeps dropping in pitch.</summary>
	/// <summary>The NEW PB stamp: the summary stamp's thud with a timpani under it, then its bells.</summary>
	private static float[] PersonalBestWave()
	{
		float[] wave = new float[Mathf.CeilToInt(_sampleRate * _personalBestSeconds)];
		float[] thud = StampWave();

		for (int i = 0; i < thud.Length; i++)
		{
			wave[i] += thud[i];
		}

		AddTimpani(wave, 0f, _fanfareTimpaniHz, _personalBestTimpani);
		Mix(wave, _personalBestNotes);

		return wave;
	}

	private static float PipWave(float frequency, float t)
	{
		float phase = 2f * Mathf.PI * frequency * t;

		return Mathf.Sin(phase) + _pipEdge * Mathf.Sin(3f * phase);
	}

	/// <summary>A warning's pips: plain tones switched on and off, a beeper rather than an instrument.</summary>
	private static FMOD.Sound Pips(Tone[] pips)
	{
		float[] wave = new float[Samples(pips)];

		foreach (Tone pip in pips)
		{
			AddPip(wave, pip);
		}

		return Clip(wave);
	}

	private static void Place(EventInstance instance, Transform at)
	{
		if (at == null)
		{
			return;
		}

		instance.set3DAttributes(at.To3DAttributes());
	}

	private static Channel Play(
		AthSound which,
		FMOD.Sound sound,
		ChannelGroup group,
		float pitch,
		float volume,
		float delaySeconds
	)
	{
		return Play(which, sound, group, pitch, volume, delaySeconds, 0f);
	}

	/// <summary>
	///     Started paused so the volume is on it before its first sample is heard, which is the difference between
	///     a beep and a beep with a click in front of it. <paramref name="pan" /> -1 is all left, 1 all right. Gives
	///     back where it plays, or none when it does not.
	/// </summary>
	private static Channel Play(
		AthSound which,
		FMOD.Sound sound,
		ChannelGroup group,
		float pitch,
		float volume,
		float delaySeconds,
		float pan
	)
	{
		float loudness = Volume(which) * volume;

		if (!sound.hasHandle() || loudness <= 0f)
		{
			return default;
		}

		RESULT result = RuntimeManager.CoreSystem.playSound(sound, group, true, out Channel channel);

		if (result != RESULT.OK)
		{
			return default;
		}

		channel.setVolume(loudness);
		channel.setPitch(pitch);
		channel.setPan(pan);
		Delay(channel, delaySeconds);
		channel.setPaused(false);
		Audition(() => IsPlaying(channel));

		return channel;
	}

	/// <summary>The kazoos behind the fanfare, each when its note comes; the notes of a chord start together.</summary>
	private static IEnumerator PlayFanfare(Transform listener)
	{
		float started = Time.unscaledTime;

		foreach ((float at, string path) in _fanfareKazoos)
		{
			float wait = started + at - Time.unscaledTime;

			if (wait > 0f)
			{
				yield return new WaitForSecondsRealtime(wait);
			}

			PlayGame(AthSound.LegendaryReveal, path, listener, _fanfareKazooLoudness);
		}
	}

	/// <summary>
	///     One of the game's own events, by its FMOD path, at the volume its setting gives it. Through FMOD Studio
	///     rather than the game's own playback, which has no volume. The game's own volume applies on top, as for
	///     every sound of the game. Played at <paramref name="at" />, or where the listener is without one.
	/// </summary>
	private static void PlayGame(AthSound which, string path, Transform at)
	{
		PlayGame(which, path, at, 1f);
	}

	/// <summary>Like the other, <paramref name="loudness" /> as loud: for a game sound that only accompanies.</summary>
	private static void PlayGame(AthSound which, string path, Transform at, float loudness)
	{
		float volume = Share(which) * loudness;

		if (volume <= 0f)
		{
			return;
		}

		try
		{
			EventInstance instance = RuntimeManager.CreateInstance(path);

			Place(instance, at);
			instance.setVolume(volume);
			instance.start();
			instance.release();
			Audition(() => IsPlaying(instance));
		}
		catch (Exception e)
		{
			Logger.LogWarning($"HudSounds: Could not play the game's sound '{path}': {e.Message}");
		}
	}

	/// <summary>A wav as it sits in the plugin. FMOD reads the header itself, so only the length is said.</summary>
	private static FMOD.Sound Recording(string resource)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);

		if (stream == null)
		{
			Logger.LogWarning($"HudSounds: '{resource}' is not in the plugin, it stays silent.");

			return default;
		}

		byte[] wav = new byte[stream.Length];
		stream.Read(wav, 0, wav.Length);

		CREATESOUNDEXINFO info = new() { cbsize = Marshal.SizeOf(typeof(CREATESOUNDEXINFO)), length = (uint)wav.Length };

		MODE mode = MODE.OPENMEMORY | MODE.CREATESAMPLE | MODE.LOOP_OFF;

		RESULT result = RuntimeManager.CoreSystem.createSound(wav, mode, ref info, out FMOD.Sound sound);

		if (result == RESULT.OK)
		{
			return sound;
		}

		Logger.LogWarning($"HudSounds: FMOD would not take '{resource}' ({result}), it stays silent.");

		return default;
	}

	private static void Release(ChannelGroup group, DSP effect)
	{
		if (group.hasHandle())
		{
			group.release();
		}

		Release(effect);
	}

	private static void Release(DSP effect)
	{
		if (!effect.hasHandle())
		{
			return;
		}

		effect.release();
	}

	private static void Release(FMOD.Sound sound)
	{
		if (!sound.hasHandle())
		{
			return;
		}

		sound.release();
	}

	/// <summary>Where the lamps' beep sits: the recording moved by the Start Light Pitch setting.</summary>
	private static float Root()
	{
		return Semitones(Plugin.Instance.MyConfig.StartLightPitch.Value);
	}

	/// <summary>As long as its last note plays.</summary>
	private static int Samples(Tone[] notes)
	{
		float end = 0f;

		foreach (Tone note in notes)
		{
			end = Mathf.Max(end, note.Start + note.Seconds);
		}

		return Mathf.CeilToInt(_sampleRate * end);
	}

	private static void Scale(float[] wave, float factor)
	{
		for (int i = 0; i < wave.Length; i++)
		{
			wave[i] *= factor;
		}
	}

	/// <summary>A pitch ratio: 0 is the recording itself, 12 an octave up.</summary>
	private static float Semitones(float semitones)
	{
		return Mathf.Pow(2f, semitones / _semitonesPerOctave);
	}

	/// <summary>How loud the sound is against the game's volume: the master times its own, nothing while one is off.</summary>
	private static float Share(AthSound which)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		SoundSetting setting = config.Sound(which);

		if (!config.Sounds.Value || (!setting.Enabled.Value && !_auditioning))
		{
			return 0f;
		}

		return Mathf.Clamp01(config.SoundVolume.Value / 100f) * setting.Share;
	}

	private static float[] StampWave()
	{
		float[] wave = new float[Mathf.CeilToInt(_sampleRate * _stampSeconds)];
		Random random = new(_knockSeed);
		float phase = 0f;

		for (int i = 0; i < wave.Length; i++)
		{
			float t = (float)i / _sampleRate;
			float frequency = Mathf.Lerp(_stampLowHz, _stampHighHz, Mathf.Exp(-t * _stampDrop));
			float knock = _knockLoudness * ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-t * _knockDecay);

			phase += 2f * Mathf.PI * frequency / _sampleRate;
			wave[i] = (Mathf.Sin(phase) * Mathf.Exp(-t * _stampDecay) + knock) * Mathf.Clamp01(t / _attackSeconds);
		}

		return wave;
	}

	private static float Swell(float t, float seconds)
	{
		return Mathf.Clamp01(Mathf.Min(t / _hornAttackSeconds, (seconds - t) / _hornReleaseSeconds));
	}

	/// <summary>Quick soft ticks, evenly spaced.</summary>
	private static Tone[] TickNotes()
	{
		Tone[] notes = new Tone[_ticks];

		for (int i = 0; i < _ticks; i++)
		{
			notes[i] = new Tone(_tickHz, i * _tickGap, _tickSeconds);
		}

		return notes;
	}

	/// <summary>
	///     One of the two timpani of the phrases: the first two phrases end on them, low and high in turn, so this one
	///     plays every other hit, starting with the <paramref name="first" />.
	/// </summary>
	private static float[] TimpaniWave(int first, float frequency)
	{
		float[] wave = new float[Mathf.CeilToInt(_sampleRate * _mythicSeconds)];

		foreach (float start in _phraseStarts.Take(2))
		{
			AddTimpaniTurns(wave, start + _timpaniAt, first, frequency);
		}

		for (int hit = first; hit < _finaleHits; hit += 2)
		{
			AddTimpani(wave, MythicClimaxSeconds + (hit + 1) * _finaleGap, frequency, 1f);
		}

		return wave;
	}

	/// <summary>The trumpet's call in every phrase, and its high C held over the climax.</summary>
	private static Tone[] TrumpetNotes()
	{
		IEnumerable<Tone> calls = _phraseStarts.SelectMany(start =>
			_trumpetCall.Select(note => new Tone(note.Frequency, start + note.Start, note.Seconds))
		);

		return calls.Append(new Tone(1046.5f, MythicClimaxSeconds, MythicFinalHitSeconds - MythicClimaxSeconds))
			.Append(new Tone(1046.5f, MythicFinalHitSeconds, _mythicSeconds - MythicFinalHitSeconds - 1f))
			.ToArray();
	}

	/// <summary>The game's own master and gameplay volume, times the sound's share.</summary>
	private static float Volume(AthSound which)
	{
		float own = _baseVolume * Share(which);

		if (own <= 0f || LobbySilence.IsGameMuted())
		{
			return 0f;
		}

		if (PlayerManager.Instance == null || PlayerManager.Instance.instellingen == null)
		{
			return own;
		}

		GameSettingsScriptableObject settings = GetSettings.Get();

		return own * Mathf.Clamp01(settings.audio_master / 100f) * Mathf.Clamp01(settings.audio_gameplay / 100f);
	}

	/// <summary>
	///     Left unnormalized on purpose - <see cref="Normalize" /> scales the finished clip, so dividing by the
	///     weights here would only be undone a moment later.
	/// </summary>
	private static float Wave(float frequency, float t)
	{
		return Partials(2f * Mathf.PI * frequency * t, _partials);
	}

	/// <summary>The pitch as a share of the note's own: steady at first, then swinging around it.</summary>
	private static float Wobble(float t)
	{
		if (t < _vibratoDelaySeconds)
		{
			return 1f;
		}

		return 1f + _vibratoDepth * Mathf.Sin(2f * Mathf.PI * _vibratoHz * (t - _vibratoDelaySeconds));
	}

	/// <summary>Where overtime starts: dark, and as loud as it goes without clipping.</summary>
	private ChannelGroup Finale()
	{
		RuntimeManager.CoreSystem.createChannelGroup("ATH Overtime", out ChannelGroup group);
		_finaleSoftener = LowPass(group);
		_finaleLimiter = Limit(group);

		return group;
	}

	private void Make()
	{
		if (_made)
		{
			return;
		}

		_made = true;
		_mythicWaves = Task.Run(ComposeMythic);
		_beep = Recording(_beepResource);
		_warHorn = Recording(_warHornResource);
		_countdown = Softened();
		_finale = Finale();
		_valley = Valley();
		_author = Clip(_authorNotes);
		_gold = Clip(_goldNotes);
		_freeSkip = Clip(_freeSkipNotes);
		_targetSkip = Clip(_targetSkipNotes);
		_clockLow = Clip(_clockLowNotes);
		_clockwork = Clip(_clockworkNotes);
		_clockStart = Clip(ClickWave(_clockStartKnocks));
		_clockStop = Clip(ClickWave(_clockStopKnocks));
		_clockPause = Clip(ClickWave(_clockPauseKnocks));
		_finalAttempt = Clip(_finalAttemptNotes);
		_heart = Clip(HeartWave());
		_lastSkip = Clip(_lastSkipNotes);
		_halfTime = Clip(_halfTimeNotes);
		_question = Clip(_questionNotes);
		_criticalSkip = Horn(_criticalSkipNotes);
		_stamp = Clip(StampWave());
		_personalBest = Clip(PersonalBestWave());
		_chime = Clip(_chimeNotes);
		_tick = Clip(TickNotes());
		_voteCast = Clip(_voteCastNotes);
		_votePassed = Clip(_votePassedNotes);
		_rivalMedal = Clip(_rivalMedalNotes);
		_rivalMatchPoint = Clip(_rivalMatchPointNotes);
		_rivalOut = Clip(_rivalOutNotes);
		_warning = Pips(_warningPips);
		_alert = Pips(_alertPips);
		_missed = Pips(_missedPips);
		_gong = Clip(GongWave());
		_commonReveal = Clip(_commonNotes);
		_uncommonReveal = Clip(_uncommonNotes);
		_rareReveal = Clip(_rareNotes);
		_epicReveal = Clip(_epicNotes);
		_legendaryDrums = FanfareDrums();
		_legendaryReveal = Horn(_legendaryNotes);
	}

	/// <summary>
	///     Hands the Mythic reveal's music to FMOD, waiting for <see cref="_mythicWaves" /> only if it is not done
	///     yet - it started with the first sound of the session, so by a recap it always is.
	/// </summary>
	private void MakeMythic()
	{
		if (_mythicMade)
		{
			return;
		}

		MythicWaves waves = _mythicWaves.Result;

		_mythicMade = true;
		_mythicPedal = Clip(waves.Pedal);
		_mythicBrass = Clip(waves.Brass);
		_mythicChoir = Clip(waves.Choir);
		_mythicLeft = Clip(waves.Left);
		_mythicRight = Clip(waves.Right);
		_mythicClimax = Clip(waves.Climax);
	}

	private void MoveToValley(EventInstance note)
	{
		if (note.getChannelGroup(out ChannelGroup group) != RESULT.OK)
		{
			Logger.LogWarning("HudSounds: The ship horn has no channel group, it plays without its reverb.");
			return;
		}

		group.getDSP(CHANNELCONTROL_DSP_INDEX.HEAD, out DSP head);
		head.disconnectAll(false, true);
		_reverb.addInput(head);
	}

	private void OvertimeHorn(float semitones)
	{
		Channel horn = Play(AthSound.Overtime, _warHorn, _finale, Semitones(semitones), _overtimeHornVolume, _now);

		if (!horn.hasHandle())
		{
			return;
		}

		FadeOut(horn, _overtimeHornFadeStart, _overtimeHornFadeEnd);
	}

	private void PlayInValley(EventInstance note)
	{
		MoveToValley(note);
		note.setPaused(false);
		note.release();
		Audition(() => IsPlaying(note));
	}

	/// <summary>All three clicks, one after the other: start, pause, stop.</summary>
	private void PreviewClicks()
	{
		ClockStart();
		Play(AthSound.ClockClick, _clockPause, default, _ownPitch, _clickVolume, _lampGapSeconds);
		Play(AthSound.ClockClick, _clockStop, default, _ownPitch, _clickVolume, _lampGapSeconds * 2f);
	}

	/// <summary>
	///     The game's boat horn blowing one very deep note, moved into the valley. It leaves the game's own mix there, so
	///     its volume is that of ATH's own sounds.
	/// </summary>
	private void ShipHorn()
	{
		Camera camera = Camera.main;
		float volume = Volume(AthSound.SnipeStart) * _shipHornVolume;

		if (camera == null || volume <= 0f || !_reverb.hasHandle())
		{
			return;
		}

		try
		{
			EventInstance note = HornNote(volume, camera.transform);

			// An event has its channel group only once FMOD Studio worked off its start.
			RuntimeManager.StudioSystem.flushCommands();
			PlayInValley(note);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"HudSounds: Could not play the ship horn: {e.Message}");
		}
	}

	/// <summary>A channel group of its own with a low-pass on it, so the beep loses its rasp and nothing else does.</summary>
	private ChannelGroup Softened()
	{
		RuntimeManager.CoreSystem.createChannelGroup("ATH Countdown", out ChannelGroup group);
		_softener = LowPass(group);

		return group;
	}

	/// <summary>The whole start countdown: two lamps and the green beep.</summary>
	private void StartLights()
	{
		Make();
		Play(AthSound.StartLights, _beep, _countdown, Root(), _fullVolume, _now);
		Play(AthSound.StartLights, _beep, _countdown, Root(), _fullVolume, _lampGapSeconds);
		Play(AthSound.StartLights, _beep, _countdown, GoPitch(), _fullVolume, _lampGapSeconds * 2f);
	}

	/// <summary>
	///     A channel group of its own that echoes like a wide valley: everything played in it is heard as it is, with a
	///     long reverb behind it.
	/// </summary>
	private ChannelGroup Valley()
	{
		RuntimeManager.CoreSystem.createChannelGroup("ATH Valley", out ChannelGroup group);

		if (RuntimeManager.CoreSystem.createDSPByType(DSP_TYPE.SFXREVERB, out _reverb) != RESULT.OK)
		{
			Logger.LogWarning(
				"HudSounds: FMOD would not make the reverb, the snipe start plays without its echo and its ship horn."
			);

			return group;
		}

		_reverb.setParameterFloat((int)DSP_SFXREVERB.DECAYTIME, _reverbMs);
		_reverb.setParameterFloat((int)DSP_SFXREVERB.EARLYDELAY, _reverbEarlyMs);
		_reverb.setParameterFloat((int)DSP_SFXREVERB.LATEDELAY, _reverbLateMs);
		_reverb.setParameterFloat((int)DSP_SFXREVERB.HFDECAYRATIO, _reverbHighDecay);
		_reverb.setParameterFloat((int)DSP_SFXREVERB.HIGHCUT, _reverbHighCutHz);
		_reverb.setParameterFloat((int)DSP_SFXREVERB.EARLYLATEMIX, _reverbLateShare);
		_reverb.setParameterFloat((int)DSP_SFXREVERB.WETLEVEL, _reverbDecibels);
		group.addDSP(0, _reverb);
		_limiter = Limit(group);

		return group;
	}

	/// <summary>The recorded war horn in the valley.</summary>
	private void WarHorn()
	{
		Channel horn = Play(AthSound.SnipeStart, _warHorn, _valley, _ownPitch, _warHornVolume, _now);

		if (!horn.hasHandle())
		{
			return;
		}

		FadeOut(horn, _warHornFadeStart, _warHornFadeEnd);
	}
}
