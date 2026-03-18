using CitosIALib.FSM;

namespace CitosIALib.Agents;

public class CorpseHerbivoreState : CorpseState
{
	public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
	{
		return default;
	}

	public override BehavioursActions GetTickBehaviour(params object[] parameters)
	{
		return default;
	}

	public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
	{
		return default;
	}
}