namespace CitosIALib.Save
{
	public sealed class SpeciesGenerationData
	{
		public EntityType Species;
		
		public int Generation;
		public float AverageFitness;
		
		public SavedAnimal[] Animals;
		
		public SpeciesArchitecture[] Architectures;
	}
}