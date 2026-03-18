using CitosIALib.FSM;

namespace CitosIALib.Agents;

public class DeathHerbivoreState : DeadState
{
	private int lives;

	public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
	{
		return default;
	}

	public override BehavioursActions GetTickBehaviour(params object[] parameters)
	{
		BehavioursActions behaviour = new BehavioursActions();

		lives = (int)parameters[0];

		behaviour.SetTransitionBehaviour(() =>
		{
			if (lives <= 0)
			{
				OnFlag.Invoke(Flags.OnTransitionCorpse);
			}
		});

		return behaviour;
	}

	public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
	{
		return default;
	}
}