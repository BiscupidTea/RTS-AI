namespace CitosIALib.Save
{
	public sealed class SpeciesGenerationData
	{
		public EntityType Species;

		public int Generation;

		public float AverageFitness;
		
		public float BestFitness;
		public int GenerationsWithoutImprovement;

		public float MutationRate;
		public float MutationStrength;

		public int InitialPopulation;
		public int Survivors;
		public int Dead;
		public bool Extinct;
		
		public SavedAnimal[] Animals;
		public int[][] BrainArchitectures;
	}
}