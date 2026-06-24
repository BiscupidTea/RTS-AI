using CitosIALib.Save;

namespace CitosIALib.ECS.Components
{
	public sealed class SimulationComponent : ECSComponent
	{
		public SimulationState State;

		public float CurrentTime;
		public float SimulationDuration;
		
		public uint GraphEntity;

		public int Generation;
		
		public SpeciesGenerationData RabbitData;
		public SpeciesGenerationData LionData;
	}

	public enum SimulationState
	{
		NoLoadGenes,
		LoadGenes,
		Start,
		Update,
		End,
		Evolve,
		Save,
		Delete
	}
}