using System;
using CitosIALib.Save;

namespace CitosIALib.Tools
{
	public static class EvolutionMutationUtility
	{
		public static void Mutate(Random random, SavedAnimal animal, float mutationRate, float mutationStrength)
		{
			if (random == null)
			{
				throw new ArgumentNullException(nameof(random));
			}

			if (animal == null)
			{
				throw new ArgumentNullException(nameof(animal));
			}

			if (animal.Brains == null)
			{
				throw new ArgumentNullException(nameof(animal.Brains));
			}

			for (int brainIndex = 0; brainIndex < animal.Brains.Length; brainIndex++)
			{
				float[] genes = animal.Brains[brainIndex];

				if (genes == null)
				{
					continue;
				}

				MutateGenes(random, genes, mutationRate, mutationStrength);
			}
		}

		private static void MutateGenes(Random random, float[] genes, float mutationRate, float mutationStrength)
		{
			for (int geneIndex = 0; geneIndex < genes.Length; geneIndex++)
			{
				if (random.NextDouble() >= mutationRate)
				{
					continue;
				}

				float mutation =
					((float)random.NextDouble() * 2f - 1f) *
					mutationStrength;

				genes[geneIndex] += mutation;
			}
		}
	}
}