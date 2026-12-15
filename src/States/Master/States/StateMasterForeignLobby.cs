using AuthorTimeHunting.States.Master.StateMachine;

namespace AuthorTimeHunting.States.Master.States;

/// <summary>The player is in a lobby no hunt belongs to. ATH leaves it alone and only waits for a start.</summary>
public class StateMasterForeignLobby(AthMasterController controller) : MasterState(controller);
