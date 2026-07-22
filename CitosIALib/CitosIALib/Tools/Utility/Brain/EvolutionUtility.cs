using System;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.ECS.Systems;
using CitosIALib.Save;

namespace CitosIALib.Tools
{
	public static class EvolutionUtility
	{
		public static SpeciesGenerationData Evolve(List<AnimalCandidate> population, SpeciesGenerationData previousGeneration,
			SpeciesGenerationData rescueGeneration, int populationSize, int eliteCount, int stagnationWindow)
		{
			if (population == null)
			{
				throw new ArgumentNullException(nameof(population));
			}

			if (previousGeneration == null)
			{
				throw new ArgumentNullException(nameof(previousGeneration));
			}

			if (rescueGeneration == null)
			{
				throw new ArgumentNullException(nameof(rescueGeneration));
			}

			if (populationSize <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(populationSize));
			}

			Random random = ServiceProvider.Instance.GetService<RandomService>().Random;


			if (population.Count == 0)
			{
				return EvolutionExtinctionUtility.CreateExtinctionGeneration(random, rescueGeneration, populationSize,
					previousGeneration.Generation + 1);
			}

			population.Sort((a, b) => b.Fitness.CompareTo(a.Fitness));

			int survivorCount = population.Count;
			
			List<SavedAnimal> animals = new List<SavedAnimal>(populationSize);
			EvolutionSelectionUtility.AddElites(animals, population, eliteCount);
			
			int currentCount = animals.Count;

			EvolutionReproductionUtility.CreateChildren(random, animals, population, populationSize);

			for (int i = currentCount; i < animals.Count; i++)
			{
				EvolutionMutationUtility.Mutate(random, animals[i], previousGeneration.MutationRate, previousGeneration.MutationStrength);
			}
			
			SpeciesGenerationData generation = BuildGeneration(previousGeneration, population, animals, populationSize, survivorCount);

			if (IsStagnated(stagnationWindow, generation))
			{
				EvolutionArchitectureUtility.EvolutionArchitectureResult result =
					EvolutionArchitectureUtility.GrowArchitectures(random, generation.BrainArchitectures, generation.Animals);

				generation.BrainArchitectures = result.Architectures;
				generation.Animals = result.Animals;
				generation.GenerationsWithoutImprovement = 0;
			}

			return generation;
		}


		private static bool IsStagnated(int stagnationWindow, SpeciesGenerationData generation)
		{
			if (stagnationWindow <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(stagnationWindow));
			}

			if (generation == null)
			{
				throw new ArgumentNullException(nameof(generation));
			}

			return generation.GenerationsWithoutImprovement >= stagnationWindow;
		}


		private static SpeciesGenerationData BuildGeneration(SpeciesGenerationData previousGeneration, List<AnimalCandidate> population,
			List<SavedAnimal> animals, int populationSize, 	int survivorCount)
		{
			if (previousGeneration == null)
			{
				throw new ArgumentNullException(nameof(previousGeneration));
			}

			if (population == null)
			{
				throw new ArgumentNullException(nameof(population));
			}

			if (animals == null)
			{
				throw new ArgumentNullException(nameof(animals));
			}


			SpeciesGenerationData generation = new SpeciesGenerationData();

			generation.Species = previousGeneration.Species;
			generation.Generation = previousGeneration.Generation + 1;

			generation.MutationRate = previousGeneration.MutationRate;
			generation.MutationStrength = previousGeneration.MutationStrength;

			generation.BrainArchitectures = CloneArchitectures(previousGeneration.BrainArchitectures);

			generation.InitialPopulation = populationSize;
			generation.Survivors = survivorCount;
			generation.Dead = populationSize - survivorCount;
			generation.Extinct = false;


			generation.AverageFitness = CalculateAverageFitness(population);

			float bestFitness = population[0].Fitness;
			generation.BestFitness = MathF.Max(previousGeneration.BestFitness, bestFitness);
			
			if (bestFitness > previousGeneration.BestFitness)
			{
				generation.GenerationsWithoutImprovement = 0;
			}
			else
			{
				generation.GenerationsWithoutImprovement = previousGeneration.GenerationsWithoutImprovement + 1;
			}
			
			generation.Animals = animals.ToArray();

			if (animals.Count > 0)
			{
				for (int i = 0; i < generation.BrainArchitectures.Length; i++)
				{
					if (generation.BrainArchitectures[i] == null)
					{
						continue;
					}

					if (i >= animals[0].Brains.Length || animals[0].Brains[i] == null)
					{
						throw new InvalidOperationException(
							$"Missing brain {i} for architecture.");
					}
				}
			}
			
			return generation;
		}

		private static int[][] CloneArchitectures(int[][] architectures)
		{
			int[][] clone = new int[architectures.Length][];

			for (int i = 0; i < architectures.Length; i++)
			{
				if (architectures[i] != null)
				{
					clone[i] = (int[])architectures[i].Clone();
				}
			}

			return clone;
		}

		private static float CalculateAverageFitness(List<AnimalCandidate> population)
		{
			float totalFitness = 0f;

			for (int i = 0; i < population.Count; i++)
			{
				totalFitness += population[i].Fitness;
			}

			return totalFitness / population.Count;
		}
	}
}