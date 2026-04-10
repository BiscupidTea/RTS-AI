using System;

namespace CitosIALib.FSM
{
	public abstract class State
	{
		public Action<Enum> OnFlag;
		public abstract BehavioursActions GetOnEnterBehaviour(params object[] parameters);
		public abstract BehavioursActions GetTickBehaviour(params object[] parameters);
		public abstract BehavioursActions GetOnExitBehaviour(params object[] parameters);
	}
}