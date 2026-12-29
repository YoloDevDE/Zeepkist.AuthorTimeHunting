using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>
///     The player is on the main menu. No hunt, ATH only waits for a start - and a notification points to a run left
///     behind by a quit or a lost connection, every time they come back here.
/// </summary>
public class StateMasterMainMenu(AthMasterController controller) : MasterState(controller)
{
	private const float _noticeSeconds = 6f;

	public override void Enter()
	{
		if (EndTimedOutRun() || AthMaster.Services.Snapshots.Saved == null)
		{
			return;
		}

		FrogNotification.Info("Unfinished ATH hunt found - open the ATH Menu to resume it", _noticeSeconds);
	}
}
