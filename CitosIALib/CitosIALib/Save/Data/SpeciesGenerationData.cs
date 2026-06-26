namespace CitosIALib.Save
{
	public sealed class SpeciesGenerationData
	{
		public EntityType Species;

		public int Generation;

		public int PopulationSize;

		public float AverageFitness;

		public int StagnationCounter;

		public float MutationRate;
		public float MutationStrength;

		public SavedAnimal[] Animals;

		public SpeciesArchitecture[] Architectures;
	}
}