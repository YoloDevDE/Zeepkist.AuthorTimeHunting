using AuthorTimeHunting.States.Master.StateMachine;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>The player is on the main menu. No hunt, ATH only waits for a start.</summary>
public class StateMasterMainMenu(AthMasterController controller) : MasterState(controller);
