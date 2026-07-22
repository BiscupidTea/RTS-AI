using System;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.ECS.Systems;
using CitosIALib.Save;

namespace CitosIALib.Tools
{
	public static class EvolutionSelectionUtility
	{
		private const float MinimumSelectionWeight = 1f;
		
		public static void AddElites(List<SavedAnimal> animals, List<AnimalCandidate> population, int eliteCount)
		{
			if (animals == null)
			{
				throw new ArgumentNullException(nameof(animals));
			}

			if (population == null)
			{
				throw new ArgumentNullException(nameof(population));
			}

			if (eliteCount < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(eliteCount));
			}
			
			if (eliteCount > population.Count)
			{
				eliteCount = population.Count;
			}

			for (int i = 0; i < eliteCount; i++)
			{
				animals.Add(BuildSavedAnimal(population[i]));
			}
		}

		public static AnimalCandidate SelectParent(Random random, List<AnimalCandidate> population)
		{
			if (random == null)
			{
				throw new ArgumentNullException(nameof(random));
			}

			if (population == null)
			{
				throw new ArgumentNullException(nameof(population));
			}

			if (population.Count == 0)
			{
				throw new InvalidOperationException("Cannot select parent from empty population.");
			}

			float totalFitness = 0f;

			for (int i = 0; i < population.Count; i++)
			{
				totalFitness += population[i].Fitness + MinimumSelectionWeight;
			}

			float roll = (float)random.NextDouble() * totalFitness;

			float accumulated = 0f;

			for (int i = 0; i < population.Count; i++)
			{
				accumulated += population[i].Fitness + MinimumSelectionWeight;

				if (accumulated >= roll)
				{
					return population[i];
				}
			}

			return population[population.Count - 1];
		}

		private static SavedAnimal BuildSavedAnimal(AnimalCandidate animal)
		{
			if (animal == null)
			{
				throw new ArgumentNullException(nameof(animal));
			}

			SavedAnimal savedAnimal = new SavedAnimal();

			savedAnimal.Brains = new float[animal.Brains.Count][];

			foreach (KeyValuePair<BrainType, float[]> pair in animal.Brains)
			{
				savedAnimal.Brains[(int)pair.Key] = (float[])pair.Value.Clone();
			}

			return savedAnimal;
		}
	}
}