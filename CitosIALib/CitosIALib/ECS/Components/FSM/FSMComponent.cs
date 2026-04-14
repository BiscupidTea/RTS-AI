using CitosIALib.Agents;

namespace CitosIALib.ECS.Components
{
	public class FSMComponent : ECSComponent
	{
		public TransitionsFlags transitionTransitionsFlag = TransitionsFlags.None;
		public Behaviours currentBehaviour = Behaviours.Idle;
	}
}