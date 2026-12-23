using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using FMOD;
using FMODSyntax;
using FMODUnity;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>
///     Everything the run ticker says out loud: the start lights counting down, and the three things that can
///     happen to the medal being chased.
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

	private const float _semitonesPerOctave = 12f;

	/// <summary>Where the beep's top end is cut off. Above it the recording rasps in the ear.</summary>
	private const float _softenHz = 2400f;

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

	/// <summary>The clock's ticks: how many, how far apart, and how high. Together as long as the summary's count.</summary>
	private const int _ticks = 12;

	private const float _tickGap = 0.065f;

	private const float _tickHz = 1760f;

	private const float _tickSeconds = 0.03f;

	private const float _ownPitch = 1f;

	private const float _now = 0f;

	/// <summary>How many semitones the highlights' cling climbs at most, so a long recap does not end up shrill.</summary>
	private const int _awardTopStep = 7;

	/// <summary>The partials every clip is built from, as a share of the fundamental.</summary>
	private static readonly float[] _partials = [1f, 0.34f, 0.16f, 0.07f];

	/// <summary>The medal getting tight: two short pips, the way a radar detector first speaks up.</summary>
	private static readonly Tone[] _warningPips = [new(1760f, 0f, 0.06f), new(1760f, 0.11f, 0.06f)];

	/// <summary>The medal about to be gone: four quicker pips, a step higher.</summary>
	private static readonly Tone[] _alertPips =
	[
		new(1975.5f, 0f, 0.045f), new(1975.5f, 0.08f, 0.045f), new(1975.5f, 0.16f, 0.045f),
		new(1975.5f, 0.24f, 0.045f)
	];

	/// <summary>The medal gone: two longer pips stepping down.</summary>
	private static readonly Tone[] _missedPips = [new(1318.5f, 0f, 0.12f), new(987.8f, 0.17f, 0.22f)];

	/// <summary>The author time taken: C major rolled up an octave and left to ring.</summary>
	private static readonly Tone[] _authorNotes =
	[
		new(523.25f, 0f, 0.9f), new(659.25f, 0.08f, 0.82f), new(783.99f, 0.16f, 0.74f), new(1046.5f, 0.24f, 0.9f)
	];

	/// <summary>Gold taken: the same roll, shorter and lower, so the author time still has something to add.</summary>
	private static readonly Tone[] _goldNotes =
		[new(392f, 0f, 0.5f), new(493.88f, 0.08f, 0.45f), new(587.33f, 0.16f, 0.5f)];

	/// <summary>A medal counted in on the level summary: two high bell notes, a ring rather than a fanfare.</summary>
	private static readonly Tone[] _chimeNotes = [new(1567.98f, 0f, 0.7f), new(2093f, 0.04f, 0.9f)];

	/// <summary>The run clock turning yellow: two soft notes down.</summary>
	private static readonly Tone[] _clockLowNotes = [new(784f, 0f, 0.18f), new(659.25f, 0.16f, 0.3f)];

	/// <summary>The next penalty skip would end the run: three notes down, more urgent than the yellow.</summary>
	private static readonly Tone[] _lastSkipNotes =
		[new(880f, 0f, 0.14f), new(698.46f, 0.15f, 0.14f), new(587.33f, 0.3f, 0.4f)];

	private Sound _alert;

	private Sound _author;

	/// <summary>The recorded countdown beep every lamp is played from.</summary>
	private Sound _beep;

	private Sound _chime;

	private Sound _clockLow;

	/// <summary>Where the beeps are played, through <see cref="_softener" />.</summary>
	private ChannelGroup _countdown;

	private Sound _gold;

	private Sound _lastSkip;

	/// <summary>The tones are made on the first beep rather than in the constructor.</summary>
	private bool _made;

	private Sound _missed;

	/// <summary>The low-pass that takes the rasp off the beep.</summary>
	private DSP _softener;

	private Sound _tick;

	private Sound _warning;

	public void Dispose()
	{
		Release(_beep);
		Release(_author);
		Release(_gold);
		Release(_clockLow);
		Release(_lastSkip);
		Release(_chime);
		Release(_tick);
		Release(_warning);
		Release(_alert);
		Release(_missed);
		ReleaseCountdown();

		_beep = default;
		_author = default;
		_gold = default;
		_clockLow = default;
		_lastSkip = default;
		_chime = default;
		_tick = default;
		_warning = default;
		_alert = default;
		_missed = default;
	}

	/// <summary>A red or amber lamp: the beep on its own, one note.</summary>
	public void Lamp()
	{
		Make();
		Play(_beep, _countdown, Root(), _fullVolume, _now);
	}

	/// <summary>The release: the beep on its own, one step higher, the way Trackmania counts.</summary>
	public void Go()
	{
		Make();
		Play(_beep, _countdown, Root() * Semitones(Plugin.Instance.MyConfig.StartLightGoStep.Value), _fullVolume,
			_now);
	}

	public void Warning()
	{
		Make();
		Play(_warning, default, _ownPitch, _warningVolume, _now);
	}

	public void Alert()
	{
		Make();
		Play(_alert, default, _ownPitch, _warningVolume, _now);
	}

	public void Missed()
	{
		Make();
		Play(_missed, default, _ownPitch, _warningVolume, _now);
	}

	public void Author()
	{
		Make();
		Play(_author, default, _ownPitch, _medalVolume, _now);
	}

	public void Gold()
	{
		Make();
		Play(_gold, default, _ownPitch, _medalVolume, _now);
	}

	/// <summary>A medal counted in on the level summary.</summary>
	public void Chime()
	{
		Make();
		Play(_chime, default, _ownPitch, _medalVolume, _now);
	}

	/// <summary>The clock counting on the level summary.</summary>
	public void Tick()
	{
		Make();
		Play(_tick, default, _ownPitch, _tickVolume, _now);
	}

	public void ClockLow()
	{
		Make();
		Play(_clockLow, default, _ownPitch, _fullVolume, _now);
	}

	public void LastSkip()
	{
		Make();
		Play(_lastSkip, default, _ownPitch, _fullVolume, _now);
	}

	/// <summary>
	///     The run is over: the game's own jingle for finding a gift. A sound of the game, so it follows the game's
	///     volume rather than ATH's.
	/// </summary>
	public void RunOver()
	{
		if (!Plugin.Instance.MyConfig.Sounds.Value)
		{
			return;
		}

		try
		{
			AudioEvents.FoundGift.Play();
		}
		catch (Exception e)
		{
			Logger.LogWarning($"HudSounds: Could not play the run-over jingle: {e.Message}");
		}
	}

	/// <summary>One more highlight of the recap: the medal chime's cling, a semitone higher every time.</summary>
	public void Award(int step)
	{
		Make();
		Play(_chime, default, Semitones(Mathf.Min(step, _awardTopStep)), _medalVolume, _now);
	}

	private void Make()
	{
		if (_made)
		{
			return;
		}

		_made = true;
		_beep = Beep();
		_countdown = Softened();
		_author = Clip(_authorNotes);
		_gold = Clip(_goldNotes);
		_clockLow = Clip(_clockLowNotes);
		_lastSkip = Clip(_lastSkipNotes);
		_chime = Clip(_chimeNotes);
		_tick = Clip(TickNotes());
		_warning = Pips(_warningPips);
		_alert = Pips(_alertPips);
		_missed = Pips(_missedPips);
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

	/// <summary>A pitch ratio: 0 is the recording itself, 12 an octave up.</summary>
	private static float Semitones(int semitones)
	{
		return Mathf.Pow(2f, semitones / _semitonesPerOctave);
	}

	/// <summary>Where the lamps' beep sits: the recording moved by the Start Light Pitch setting.</summary>
	private static float Root()
	{
		return Semitones(Plugin.Instance.MyConfig.StartLightPitch.Value);
	}

	/// <summary>
	///     Started paused so the volume is on it before its first sample is heard, which is the difference between
	///     a beep and a beep with a click in front of it.
	/// </summary>
	private static void Play(Sound sound, ChannelGroup group, float pitch, float volume, float delaySeconds)
	{
		if (!sound.hasHandle())
		{
			return;
		}

		RESULT result = RuntimeManager.CoreSystem.playSound(sound, group, true, out Channel channel);

		if (result != RESULT.OK)
		{
			return;
		}

		channel.setVolume(Volume() * volume);
		channel.setPitch(pitch);
		Delay(channel, delaySeconds);
		channel.setPaused(false);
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

	/// <summary>A channel group of its own with a low-pass on it, so the beep loses its rasp and nothing else does.</summary>
	private ChannelGroup Softened()
	{
		RuntimeManager.CoreSystem.createChannelGroup("ATH Countdown", out ChannelGroup group);

		if (RuntimeManager.CoreSystem.createDSPByType(DSP_TYPE.LOWPASS_SIMPLE, out _softener) != RESULT.OK)
		{
			Logger.LogWarning("HudSounds: FMOD would not make the low-pass, the beep plays unsoftened.");

			return group;
		}

		_softener.setParameterFloat((int)DSP_LOWPASS_SIMPLE.CUTOFF, _softenHz);
		group.addDSP(0, _softener);

		return group;
	}

	private void ReleaseCountdown()
	{
		if (_countdown.hasHandle())
		{
			_countdown.release();
		}

		if (_softener.hasHandle())
		{
			_softener.release();
		}

		_countdown = default;
		_softener = default;
	}

	/// <summary>The wav as it sits in the plugin. FMOD reads the header itself, so only the length is said.</summary>
	private static Sound Beep()
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(_beepResource);

		if (stream == null)
		{
			Logger.LogWarning($"HudSounds: '{_beepResource}' is not in the plugin, the countdown stays silent.");

			return default;
		}

		byte[] wav = new byte[stream.Length];
		stream.Read(wav, 0, wav.Length);

		CREATESOUNDEXINFO info = new() { cbsize = Marshal.SizeOf(typeof(CREATESOUNDEXINFO)), length = (uint)wav.Length };

		MODE mode = MODE.OPENMEMORY | MODE.CREATESAMPLE | MODE.LOOP_OFF;

		RESULT result = RuntimeManager.CoreSystem.createSound(wav, mode, ref info, out Sound sound);

		if (result == RESULT.OK)
		{
			return sound;
		}

		Logger.LogWarning($"HudSounds: FMOD would not take the beep ({result}), the countdown stays silent.");

		return default;
	}

	private static void Release(Sound sound)
	{
		if (!sound.hasHandle())
		{
			return;
		}

		sound.release();
	}

	/// <summary>The game's own master and gameplay volume, times ATH's volume; nothing while ATH's sounds are off.</summary>
	private static float Volume()
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		if (!config.Sounds.Value)
		{
			return 0f;
		}

		float own = _baseVolume * Mathf.Clamp01(config.SoundVolume.Value / 100f);

		if (PlayerManager.Instance == null || PlayerManager.Instance.instellingen == null)
		{
			return own;
		}

		GameSettingsScriptableObject settings = GetSettings.Get();

		return own * Mathf.Clamp01(settings.audio_master / 100f) * Mathf.Clamp01(settings.audio_gameplay / 100f);
	}

	/// <summary>Notes that ring out like a struck bell.</summary>
	private static Sound Clip(Tone[] notes)
	{
		float[] wave = new float[Samples(notes)];

		Mix(wave, notes);

		return Clip(wave);
	}

	/// <summary>A warning's pips: plain tones switched on and off, a beeper rather than an instrument.</summary>
	private static Sound Pips(Tone[] pips)
	{
		float[] wave = new float[Samples(pips)];

		foreach (Tone pip in pips)
		{
			AddPip(wave, pip);
		}

		return Clip(wave);
	}

	/// <summary>
	///     Raw PCM handed to FMOD as if it were a file in memory: no header, no decoding, and
	///     <see
	///         cref="FMOD.CREATESOUNDEXINFO" />
	///     saying what the bytes are instead.
	/// </summary>
	private static Sound Clip(float[] wave)
	{
		byte[] pcm = Pcm(wave);

		CREATESOUNDEXINFO info = new()
		{
			cbsize = Marshal.SizeOf(typeof(CREATESOUNDEXINFO)),
			length = (uint)pcm.Length,
			numchannels = _channels,
			defaultfrequency = _sampleRate,
			format = SOUND_FORMAT.PCMFLOAT
		};

		MODE mode = MODE.OPENMEMORY | MODE.OPENRAW | MODE.CREATESAMPLE | MODE.LOOP_OFF;

		RESULT result = RuntimeManager.CoreSystem.createSound(pcm, mode, ref info, out Sound sound);

		if (result == RESULT.OK)
		{
			return sound;
		}

		Logger.LogWarning($"HudSounds: FMOD would not take the tone ({result}), the ticker stays silent.");

		return default;
	}

	private static byte[] Pcm(float[] wave)
	{
		Normalize(wave);

		byte[] pcm = new byte[wave.Length * sizeof(float)];

		Buffer.BlockCopy(wave, 0, pcm, 0, pcm.Length);

		return pcm;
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

	private static void Mix(float[] wave, Tone[] notes)
	{
		foreach (Tone note in notes)
		{
			Add(wave, note);
		}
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

	private static float PipWave(float frequency, float t)
	{
		float phase = 2f * Mathf.PI * frequency * t;

		return Mathf.Sin(phase) + _pipEdge * Mathf.Sin(3f * phase);
	}

	/// <summary>Full volume for the whole pip, with a short fade at each end instead of a bell's decay.</summary>
	private static float Gate(float t, float seconds)
	{
		return Mathf.Clamp01(Mathf.Min(t, seconds - t) / _pipFadeSeconds);
	}

	/// <summary>
	///     Left unnormalized on purpose - <see cref="Normalize" /> scales the finished clip, so dividing by the
	///     weights here would only be undone a moment later.
	/// </summary>
	private static float Wave(float frequency, float t)
	{
		float phase = 2f * Mathf.PI * frequency * t;
		float sum = 0f;

		for (int partial = 0; partial < _partials.Length; partial++)
		{
			sum += _partials[partial] * Mathf.Sin(phase * (partial + 1));
		}

		return sum;
	}

	private static float Envelope(float t, float seconds)
	{
		if (t < _attackSeconds)
		{
			return t / _attackSeconds;
		}

		return Mathf.Exp(-_decayRate * (t - _attackSeconds) / seconds);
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

	private static float Peak(float[] wave)
	{
		float peak = 0f;

		foreach (float sample in wave)
		{
			peak = Mathf.Max(peak, Mathf.Abs(sample));
		}

		return peak;
	}

	private static void Scale(float[] wave, float factor)
	{
		for (int i = 0; i < wave.Length; i++)
		{
			wave[i] *= factor;
		}
	}
}
