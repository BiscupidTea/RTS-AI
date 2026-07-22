using System;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.ECS.Systems;
using CitosIALib.Save;

namespace CitosIALib.Tools
{
	public static class EvolutionReproductionUtility
	{
		public static void CreateChildren(Random random, List<SavedAnimal> animals, List<AnimalCandidate> population,
			int populationSize)
		{
			if (random == null)
			{
				throw new ArgumentNullException(nameof(random));
			}

			if (animals == null)
			{
				throw new ArgumentNullException(nameof(animals));
			}

			if (population == null)
			{
				throw new ArgumentNullException(nameof(population));
			}

			if (population.Count == 0)
			{
				throw new InvalidOperationException("Cannot create children from empty population.");
			}

			if (populationSize < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(populationSize));
			}

			while (animals.Count < populationSize)
			{
				AnimalCandidate parentA = EvolutionSelectionUtility.SelectParent(random, population);
				AnimalCandidate parentB = EvolutionSelectionUtility.SelectParent(random, population);

				SavedAnimal child = Crossover(random, parentA, parentB);

				animals.Add(child);
			}
		}

		public static SavedAnimal Crossover(Random random, AnimalCandidate parentA, AnimalCandidate parentB)
		{
			if (random == null)
			{
				throw new ArgumentNullException(nameof(random));
			}

			if (parentA == null)
			{
				throw new ArgumentNullException(nameof(parentA));
			}

			if (parentB == null)
			{
				throw new ArgumentNullException(nameof(parentB));
			}

			if (parentA.Brains.Count != parentB.Brains.Count)
			{
				throw new InvalidOperationException("Parents have different brain definitions.");
			}

			SavedAnimal child = new SavedAnimal();

			child.Brains = new float[parentA.Brains.Count][];

			foreach (KeyValuePair<BrainType, float[]> pair in parentA.Brains)
			{
				BrainType brainType = pair.Key;

				if (!parentB.Brains.TryGetValue(brainType, out float[] genesB))
				{
					throw new InvalidOperationException("Parents have different brain definitions.");
				}

				float[] genesA = pair.Value;

				if (genesA == null || genesB == null)
				{
					throw new InvalidOperationException("Cannot crossover null genes.");
				}

				if (genesA.Length != genesB.Length)
				{
					throw new InvalidOperationException("Parents have different genome sizes.");
				}

				child.Brains[(int)brainType] = CrossoverGenes(random, genesA, genesB);
			}

			return child;
		}
		
		public static SavedAnimal Crossover(Random random, SavedAnimal parentA, SavedAnimal parentB)
		{
			if (random == null)
			{
				throw new ArgumentNullException(nameof(random));
			}

			if (parentA == null)
			{
				throw new ArgumentNullException(nameof(parentA));
			}

			if (parentB == null)
			{
				throw new ArgumentNullException(nameof(parentB));
			}

			if (parentA.Brains == null || parentB.Brains == null)
			{
				throw new InvalidOperationException("Parents must have brains.");
			}

			if (parentA.Brains.Length != parentB.Brains.Length)
			{
				throw new InvalidOperationException("Parents have different brain definitions.");
			}

			SavedAnimal child = new SavedAnimal();
			child.Brains = new float[parentA.Brains.Length][];

			for (int brainIndex = 0; brainIndex < parentA.Brains.Length; brainIndex++)
			{
				float[] genesA = parentA.Brains[brainIndex];
				float[] genesB = parentB.Brains[brainIndex];

				if (genesA == null && genesB == null)
				{
					continue;
				}

				if (genesA == null || genesB == null)
				{
					throw new InvalidOperationException("Parents have different brain definitions.");
				}

				if (genesA.Length != genesB.Length)
				{
					throw new InvalidOperationException("Parents have different genome sizes.");
				}

				child.Brains[brainIndex] = CrossoverGenes(random, genesA, genesB);
			}

			return child;
		}

		private static float[] CrossoverGenes(Random random, float[] genesA, float[] genesB)
		{
			float[] childGenes = new float[genesA.Length];

			int pivot = random.Next(genesA.Length);

			for (int i = 0; i < genesA.Length; i++)
			{
				if (i < pivot)
				{
					childGenes[i] = genesA[i];
				}
				else
				{
					childGenes[i] = genesB[i];
				}
			}

			return childGenes;
		}
	}
}