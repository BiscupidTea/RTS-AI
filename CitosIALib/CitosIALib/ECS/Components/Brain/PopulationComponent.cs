namespace CitosIALib.ECS.Components
{
	public sealed class PopulationComponent : ECSComponent
	{
		public BrainType BrainType;
		
		public int Generation;
		
		public int PopulationSize;
		
		public float AverageFitness;
		public float BestFitness;
		public float PreviousAverageFitness;
		
		public int StagnationGenerations;
	}
}