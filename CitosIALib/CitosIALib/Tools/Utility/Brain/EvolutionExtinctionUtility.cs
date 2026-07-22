using System;
using System.Collections.Generic;
using CitosIALib.Save;

namespace CitosIALib.Tools
{
	public static class EvolutionExtinctionUtility
	{
		private const float MutationIncreaseMultiplier = 1.5f;
		private const float MaximumMutationRate = 1f;
		private const float MaximumMutationStrength = 5f;

		public static SpeciesGenerationData CreateExtinctionGeneration(Random random, SpeciesGenerationData rescueGeneration, int populationSize, int currentGeneration)
		{
			if (random == null)
			{
				throw new ArgumentNullException(nameof(random));
			}

			if (rescueGeneration == null)
			{
				throw new ArgumentNullException(nameof(rescueGeneration));
			}

			if (rescueGeneration.Animals == null || rescueGeneration.Animals.Length == 0)
			{
				throw new InvalidOperationException("Cannot recover extinction without rescue animals.");
			}

			if (populationSize <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(populationSize));
			}

			SpeciesGenerationData generation = new SpeciesGenerationData();

			generation.Species = rescueGeneration.Species;
			generation.Generation = currentGeneration;

			generation.BrainArchitectures = rescueGeneration.BrainArchitectures;

			generation.MutationRate = MathF.Min(MaximumMutationRate, rescueGeneration.MutationRate * MutationIncreaseMultiplier);
			generation.MutationStrength = MathF.Min(MaximumMutationStrength, rescueGeneration.MutationStrength * MutationIncreaseMultiplier);

			generation.InitialPopulation = populationSize;
			generation.Survivors = 0;
			generation.Dead = populationSize;
			generation.Extinct = true;

			generation.AverageFitness = 0f;
			generation.BestFitness = 0f;
			generation.GenerationsWithoutImprovement = 0;

			List<SavedAnimal> animals = new List<SavedAnimal>(populationSize);

			while (animals.Count < populationSize)
			{
				SavedAnimal parentA = rescueGeneration.Animals[random.Next(rescueGeneration.Animals.Length)];
				SavedAnimal parentB = rescueGeneration.Animals[random.Next(rescueGeneration.Animals.Length)];

				SavedAnimal child = EvolutionReproductionUtility.Crossover(random, parentA, parentB);

				EvolutionMutationUtility.Mutate(random, child, generation.MutationRate, generation.MutationStrength);

				animals.Add(child);
			}

			generation.Animals = animals.ToArray();

			return generation;
		}
	}
}