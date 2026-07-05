namespace CitosIALib.ECS.Components
{
	public sealed class SimulationComponent : ECSComponent
	{
		public SimulationState State;

		public float CurrentTime;
		public float SimulationDuration;
		
		public uint GraphEntity;

		public int RabbitGeneration;
		public int LionGeneration;
	}

	public enum SimulationState
	{
		Load,
		Update,
		End,
		Evolve,
		Delete
	}
}