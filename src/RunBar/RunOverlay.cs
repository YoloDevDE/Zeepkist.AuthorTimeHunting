using System.Collections.Generic;
using AuthorTimeHunting.Hud;
using AuthorTimeHunting.LevelCard;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>
///     The Hunt Bar: the score, the time left, what a skip costs and the timeline - as a band along an edge
///     (<see cref="RunBarRow" />), down a side (<see cref="RunBarColumn" />) or as an L around a corner
///     (<see cref="RunBarCorner" />), wherever the settings put it (<see cref="RunBarPlacement" />). Moving the mouse slides the
///     Hunt Controls out; the level itself is the <see cref="LevelCard" />'s. Once the run is over the controls stay out.
/// </summary>
public class RunOverlay : HudElement
{
	/// <summary>What stands on the message drawer while everything is out to look at.</summary>
	private const string _sampleMessage = "MESSAGES COME HERE";

	/// <summary>How long the controls take to slide all the way out, or back in.</summary>
	private const float _revealSeconds = 0.18f;

	/// <summary>How long the made-up bar stays after the pointer has left the place picker.</summary>
	private const float _previewSeconds = 0.3f;

	/// <summary>How long a new author medal's count stays green, and how long it then takes to fade back.</summary>
	private const float _flashSeconds = 0.85f;

	private const float _settleSeconds = 0.8f;

	/// <summary>First of the hunt's windows to come in.</summary>
	private readonly UiFadeIn _fade = new(0.5f);

	/// <summary>Whether the mouse is in use, which brings the controls out. Over the bar they stay out regardless.</summary>
	private readonly PointerActivity _pointer = new();

	private readonly Dictionary<HudLayout, IRunBarShape> _shapes;

	/// <summary>When the author medal count last went up.</summary>
	private float _authorGained = float.NegativeInfinity;

	/// <summary>The author medal count last seen, or -1 before the first; a rise is what flashes.</summary>
	private int _authorMedals = -1;

	private RunBarFrame _frame;

	/// <summary>Where the bar stands this frame with all that is out.</summary>
	private ImRect _place;

	/// <summary>Until when the made-up bar shows.</summary>
	private float _previewUntil;

	/// <summary>How far the controls are out: 0 hidden under the bar, 1 all the way out.</summary>
	private float _reveal;

	/// <summary>Whether the controls are wanted: while the mouse is in use, and once the hunt is over.</summary>
	private bool _wanted;

	public RunOverlay(MedalArt medals)
		: base("ATH Run Bar", HudTarget.RunBar)
	{
		_shapes = new Dictionary<HudLayout, IRunBarShape>
		{
			[HudLayout.Horizontal] = new RunBarRow(medals),
			[HudLayout.Vertical] = new RunBarColumn(medals),
			[HudLayout.Corner] = new RunBarCorner(medals),
		};
	}

	public override HudWindow Window => Plugin.Instance.MyConfig.RunBarWindow;

	public override UiFadeIn OwnFade => _fade;

	public override bool KeepsRoom => true;

	/// <summary>Starting a hunt arms the bar; the first level is what puts it on screen.</summary>
	public IHuntRun ActiveRun
	{
		get;
		set
		{
			field = value;
			RunMessage.Clear();
			VoteMessage.Clear();
		}
	}

	public RunBarPose Pose { get; set; }

	/// <summary>
	///     How much room the bar takes with the Hunt Controls all the way out, so nothing has to move when they come;
	///     nothing while it is not on screen. The elements sharing its place go after it.
	/// </summary>
	public Vector2 Footprint { get; private set; }

	/// <summary>Where the bar stands with all that is out under it, or null while it is hidden or not Horizontal.</summary>
	public ImRect? Row => Footprint.y > 0f && Window.Layout.Value == HudLayout.Horizontal ? _place : null;

	/// <summary>Whether the made-up bar is up: while its place is being picked and no hunt runs.</summary>
	public bool Previewing => ActiveRun == null && Time.unscaledTime < _previewUntil;

	/// <summary>Whether a message or a vote can be seen on it.</summary>
	public bool OnScreen => Footprint != Vector2.zero && !Hidden;

	protected override float BaseScale => 1f;

	/// <summary>Whether the HUD Editor shows what While Driving does, which the mouse in use does not stop.</summary>
	private bool PreviewsDriving =>
		Window.WhileDriving.Value != DrivingMode.DoNothing && Plugin.Instance.Services.HudElements.PreviewsDriving;

	/// <summary>It stands where its layout puts it, and the others go after it.</summary>
	public override ImRect? Dock(ImGui gui, Vector2 size)
	{
		return _place;
	}

	public override void Follow(RunHudView view, HudLook look)
	{
		RunHudView seen = Seen(view);

		if (seen == null || !Shows(view))
		{
			return;
		}

		string sample = look == HudLook.AllOut ? _sampleMessage : null;

		_wanted = WantsControls(look, _pointer.Active() || MouseOver || seen.Over);
		RunMessage.Tick(seen.DrawerLine ?? sample, seen.DrawerLine == null ? Color.Style.Status.Close : seen.DrawerColour);
		VoteMessage.Tick();
		_reveal = Mathf.MoveTowards(_reveal, _wanted ? 1f : 0f, Time.unscaledDeltaTime / _revealSeconds);
		base.Follow(view, look);
	}

	/// <summary>Puts a made-up bar on screen for a moment, so its place can be picked while it is seen.</summary>
	public void Preview()
	{
		_previewUntil = Time.unscaledTime + _previewSeconds;
	}

	public override void Rest()
	{
		Footprint = Vector2.zero;
	}

	public override bool Shows(RunHudView view)
	{
		return Plugin.Instance.MyConfig.ShowRunBar.Value && (view != null || Previewing);
	}

	/// <summary>Its shapes are not one rectangle, so they paint their backs themselves.</summary>
	protected override void DrawBack(ImGui gui, ImRect rect, RunHudView view)
	{
	}

	protected override void DrawContent(ImGui gui, ImRect rect, RunHudView view, AthCtx ctx)
	{
		_shapes[Window.Layout.Value].Draw(gui, rect, _frame);
	}

	/// <summary>While the controls are out or a vote to skip is being counted, driving changes nothing.</summary>
	protected override DrivingMode Mode(HudLook look)
	{
		if (Pose != RunBarPose.Live)
		{
			return Pose == RunBarPose.Compact ? DrivingMode.Compact : DrivingMode.DoNothing;
		}

		if (look == HudLook.Driving && (_wanted || VoteMessage.Out > 0f))
		{
			return DrivingMode.DoNothing;
		}

		return base.Mode(look);
	}

	protected override Vector2 Size(ImGui gui, RunHudView view, AthCtx ctx)
	{
		IRunBarShape shape = _shapes[Window.Layout.Value];

		_frame = Frame(gui, Seen(view));
		_place = HudStack.OnScreen(gui, shape.Place(gui, _frame));
		Footprint = shape.Footprint(gui, _frame);

		return Footprint;
	}

	/// <summary>The author count's color: green for a moment after a new medal, then back to its own.</summary>
	private Color32 AuthorColour(ImGui gui, int count)
	{
		Track(count);

		float since = Time.unscaledTime - _authorGained;
		float green = 1f - Mathf.Clamp01((since - _flashSeconds) / _settleSeconds);
		Color32 own = count == 0 ? UiText.Muted(gui) : Color.Zeepkist.Medal.AuthorText;

		return Color32.Lerp(own, Color.Style.Status.Positive, green);
	}

	private RunBarFrame Frame(ImGui gui, RunHudView view)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		HudLayout layout = Window.Layout.Value;

		return new RunBarFrame
		{
			Run = ActiveRun,
			View = view,
			Vertical = RunBarPlacement.Row(layout, Window.Vertical.Value),
			Horizontal = RunBarPlacement.Column(layout, Window.Horizontal.Value),
			Reveal = UiMotion.Ease(_reveal),
			Open = 1f - Compact,
			AuthorColour = AuthorColour(gui, view.AuthorMedals),
			Mirrored = Window.Mirrored(config.RunBarMirrorHorizontal),
			Flipped = Window.Flipped(config.RunBarMirrorVertical),
		};
	}

	/// <summary>The hunt's view, or the made-up one while the bar's place is being picked.</summary>
	private RunHudView Seen(RunHudView view)
	{
		return view == null && Previewing ? RunHudView.Preview() : view;
	}

	/// <summary>Notes a rise in the author medals. The first count of a run, or a lower one, is just taken.</summary>
	private void Track(int count)
	{
		if (count == _authorMedals)
		{
			return;
		}

		bool gained = _authorMedals >= 0 && count > _authorMedals;

		_authorMedals = count;

		if (!gained)
		{
			return;
		}

		_authorGained = Time.unscaledTime;
	}

	/// <summary>Whether the controls are to come out: as the mouse says, unless a look or a picture asks for something else.</summary>
	private bool WantsControls(HudLook look, bool used)
	{
		if (Pose != RunBarPose.Live)
		{
			return Pose == RunBarPose.Controls;
		}

		return look switch
		{
			HudLook.AllOut => true,
			HudLook.Compact => false,
			_ => used && !PreviewsDriving,
		};
	}
}
