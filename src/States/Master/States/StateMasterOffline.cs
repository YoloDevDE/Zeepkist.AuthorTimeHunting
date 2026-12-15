using AuthorTimeHunting.States.Master.StateMachine;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>The player is somewhere offline - singleplayer, adventure, a loading scene. No hunt, ATH only waits for a start.</summary>
public class StateMasterOffline(AthMasterController controller) : MasterState(controller);
