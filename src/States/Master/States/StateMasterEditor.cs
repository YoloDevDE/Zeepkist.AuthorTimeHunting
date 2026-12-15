using AuthorTimeHunting.States.Master.StateMachine;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>The player is in a level editor. No hunt, ATH only waits for a start.</summary>
public class StateMasterEditor(AthMasterController controller) : MasterState(controller);
