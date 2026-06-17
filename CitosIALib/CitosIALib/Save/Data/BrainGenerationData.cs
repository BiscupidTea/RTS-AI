namespace CitosIALib.Save
{
	public sealed class BrainGenerationData
	{
		public int[] Layers;

		public SavedGenome[] Genomes;

		public float AverageFitness;
		public float BestFitness;

		public int StagnationGenerations;
	}
}