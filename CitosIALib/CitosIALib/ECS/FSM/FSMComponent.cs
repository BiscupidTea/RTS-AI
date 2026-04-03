using CitosIALib.Agents;

namespace CitosIALib.ECS
{
	public class FSMComponent : ECSComponent
	{
		public TransitionsFlags transitionTransitionsFlag = TransitionsFlags.None;
		public Behaviours currentBehaviour = Behaviours.Idle;
	}
}