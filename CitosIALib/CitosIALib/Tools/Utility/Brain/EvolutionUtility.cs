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
			Random random = ServiceProvider.Instance.GetService<RandomService>().Random;

			if (population.Count == 0)
			{
				return HandleExtinction(random, rescueGeneration, populationSize, previousGeneration.Generation + 1);
			}

			population.Sort((a, b) => b.Fitness.CompareTo(a.Fitness));

			bool architectureChanged = false;

			if (IsStagnated(stagnationWindow, previousGeneration))
			{
				previousGeneration = GrowArchitectures(random, previousGeneration);
				architectureChanged = true;
			}

			List<SavedAnimal> animals = new List<SavedAnimal>(populationSize);

			if (architectureChanged)
			{
				foreach (SavedAnimal animal in previousGeneration.Animals)
				{
					animals.Add(animal);
				}

				CreateChildren(random, animals, population, populationSize, previousGeneration.MutationRate, previousGeneration.MutationStrength);
			}
			else
			{
				AddElites(animals, population, eliteCount);
				CreateChildren(random, animals, population, populationSize, previousGeneration.MutationRate, previousGeneration.MutationStrength);
			}

			return BuildGeneration(previousGeneration, population, animals);
		}

		private static SpeciesGenerationData HandleExtinction(Random random, SpeciesGenerationData rescueGeneration, int populationSize,
			int currentGeneration)
		{
			SpeciesGenerationData newGeneration = new SpeciesGenerationData();

			newGeneration.Species = rescueGeneration.Species;
			newGeneration.Generation = currentGeneration;

			newGeneration.BrainArchitectures = rescueGeneration.BrainArchitectures;

			newGeneration.MutationRate = MathF.Min(1f, rescueGeneration.MutationRate * 1.5f);
			newGeneration.MutationStrength = MathF.Min(5f, rescueGeneration.MutationStrength * 1.5f);

			newGeneration.AverageFitness = 0f;
			newGeneration.BestFitness = 0f;
			newGeneration.GenerationsWithoutImprovement = 0;

			List<SavedAnimal> animals = new List<SavedAnimal>(populationSize);

			while (animals.Count < populationSize)
			{
				SavedAnimal parentA = rescueGeneration.Animals[random.Next(rescueGeneration.Animals.Length)];

				SavedAnimal parentB = rescueGeneration.Animals[random.Next(rescueGeneration.Animals.Length)];

				SavedAnimal child = Crossover(random, parentA, parentB);

				Mutate(random, child, newGeneration.MutationRate, newGeneration.MutationStrength);

				animals.Add(child);
			}

			newGeneration.Animals = animals.ToArray();

			return newGeneration;
		}

		private static bool IsStagnated(int stagnationWindow, SpeciesGenerationData generation)
		{
			return generation.GenerationsWithoutImprovement >= stagnationWindow;
		}

		private static SpeciesGenerationData GrowArchitectures(Random random, SpeciesGenerationData generation)
		{
			SpeciesGenerationData newGeneration = new SpeciesGenerationData();

			newGeneration.Species = generation.Species;
			newGeneration.Generation = generation.Generation;

			newGeneration.MutationRate = generation.MutationRate * 1.25f;
			newGeneration.MutationStrength = generation.MutationStrength * 1.25f;

			newGeneration.AverageFitness = generation.AverageFitness;

			newGeneration.BestFitness = generation.BestFitness;
			newGeneration.GenerationsWithoutImprovement = 0;

			ArchitectureGrowth growth;

			newGeneration.BrainArchitectures = ApplyArchitectureGrowth(random, generation.BrainArchitectures, out growth);
			newGeneration.Animals =
				GrowAnimalGenomes(random, generation.Animals, generation.BrainArchitectures, newGeneration.BrainArchitectures, growth);

			return newGeneration;
		}

		private static int[][] ApplyArchitectureGrowth(Random random, int[][] architectures, out ArchitectureGrowth growth)
		{
			int[][] newArchitectures = new int[architectures.Length][];

			List<int> validBrains = new List<int>();

			for (int i = 0; i < architectures.Length; i++)
			{
				if (architectures[i] == null)
				{
					continue;
				}

				newArchitectures[i] = (int[])architectures[i].Clone();
				validBrains.Add(i);
			}

			growth = new ArchitectureGrowth();

			if (validBrains.Count == 0)
			{
				return newArchitectures;
			}

			growth.BrainIndex = validBrains[random.Next(validBrains.Count)];

			int[] selectedArchitecture = newArchitectures[growth.BrainIndex];

			if (selectedArchitecture.Length <= 2)
			{
				return newArchitectures;
			}

			if (random.NextDouble() < 0.5)
			{
				growth.Type = GrowthType.AddNeuron;

				growth.LayerIndex = random.Next(1, selectedArchitecture.Length - 1);
				growth.AddedNeurons = random.Next(1, 3);

				selectedArchitecture[growth.LayerIndex] += growth.AddedNeurons;
			}
			else
			{
				growth.Type = GrowthType.AddLayer;

				growth.LayerIndex = selectedArchitecture.Length - 1;
				growth.AddedNeurons = random.Next(2, 6);

				int[] newArchitecture = new int[selectedArchitecture.Length + 1];

				for (int i = 0; i < selectedArchitecture.Length - 1; i++)
				{
					newArchitecture[i] = selectedArchitecture[i];
				}

				newArchitecture[newArchitecture.Length - 2] = growth.AddedNeurons;
				newArchitecture[newArchitecture.Length - 1] = selectedArchitecture[selectedArchitecture.Length - 1];

				newArchitectures[growth.BrainIndex] = newArchitecture;
			}

			return newArchitectures;
		}

		private static SavedAnimal[] GrowAnimalGenomes(Random random, SavedAnimal[] animals, int[][] oldArchitectures, int[][] newArchitectures,
			ArchitectureGrowth growth)
		{
			SavedAnimal[] newAnimals = new SavedAnimal[animals.Length];

			for (int animalIndex = 0; animalIndex < animals.Length; animalIndex++)
			{
				SavedAnimal animal = new SavedAnimal();
				animal.Brains = new float[newArchitectures.Length][];

				for (int brainIndex = 0; brainIndex < animal.Brains.Length; brainIndex++)
				{
					float[] oldGenes = animals[animalIndex].Brains[brainIndex];

					if (oldGenes == null)
					{
						continue;
					}

					if (brainIndex != growth.BrainIndex)
					{
						animal.Brains[brainIndex] = (float[])oldGenes.Clone();
						continue;
					}

					if (growth.Type == GrowthType.AddNeuron)
					{
						animal.Brains[brainIndex] =
							ExpandGenome(oldGenes, oldArchitectures[brainIndex], newArchitectures[brainIndex], random);
					}
					else
					{
						animal.Brains[brainIndex] =
							RebuildGenome(oldGenes, oldArchitectures[brainIndex], newArchitectures[brainIndex], random);
					}
				}

				newAnimals[animalIndex] = animal;
			}

			return newAnimals;
		}

		private static float[] ExpandGenome(float[] oldGenes, int[] oldArchitecture, int[] newArchitecture, Random random)
		{
			int newSize = CalculateGenomeSize(newArchitecture);

			float[] newGenes = new float[newSize];

			int copy = Math.Min(oldGenes.Length, newGenes.Length);

			Array.Copy(oldGenes, newGenes, copy);

			for (int i = copy; i < newGenes.Length; i++)
			{
				newGenes[i] = RandomRange(random, -1f, 1f);
			}

			return newGenes;
		}

		private static float[] RebuildGenome(float[] oldGenes, int[] oldArchitecture, int[] newArchitecture, Random random)
		{
			int size = CalculateGenomeSize(newArchitecture);

			float[] newGenes = new float[size];

			for (int i = 0; i < newGenes.Length; i++)
			{
				newGenes[i] = RandomRange(random, -1f, 1f);
			}

			return newGenes;
		}

		private static int CalculateGenomeSize(int[] architecture)
		{
			int total = 0;

			for (int i = 0; i < architecture.Length - 1; i++)
			{
				int inputNeurons = architecture[i];
				int outputNeurons = architecture[i + 1];

				int weights = inputNeurons * outputNeurons;
				int bias = outputNeurons;

				total += weights + bias;
			}

			return total;
		}

		private static float RandomRange(Random random, float min, float max)
		{
			return (float)(random.NextDouble() * (max - min) + min);
		}

		private static SpeciesGenerationData BuildGeneration(SpeciesGenerationData previousGeneration, List<AnimalCandidate> population,
			List<SavedAnimal> animals)
		{
			SpeciesGenerationData generation = new SpeciesGenerationData();

			generation.Species = previousGeneration.Species;
			generation.Generation = previousGeneration.Generation + 1;

			generation.MutationRate = previousGeneration.MutationRate;
			generation.MutationStrength = previousGeneration.MutationStrength;

			generation.BrainArchitectures = previousGeneration.BrainArchitectures;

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

			return generation;

			float CalculateAverageFitness(List<AnimalCandidate> totalPopulation)
			{
				float totalFitness = 0f;

				foreach (AnimalCandidate animal in totalPopulation)
				{
					totalFitness += animal.Fitness;
				}

				return totalFitness / totalPopulation.Count;
			}
		}

		private static void AddElites(List<SavedAnimal> animals, List<AnimalCandidate> population, int eliteCount)
		{
			int count = eliteCount;

			if (count > population.Count)
			{
				count = population.Count;
			}

			for (int i = 0; i < count; i++)
			{
				animals.Add(BuildSavedAnimal(population[i]));
			}
		}

		private static SavedAnimal BuildSavedAnimal(AnimalCandidate animal)
		{
			SavedAnimal savedAnimal = new SavedAnimal();

			savedAnimal.Brains = new float[animal.Brains.Count][];

			foreach (KeyValuePair<BrainType, float[]> pair in animal.Brains)
			{
				savedAnimal.Brains[(int)pair.Key] = (float[])pair.Value.Clone();
			}

			return savedAnimal;
		}

		private static void CreateChildren(Random random, List<SavedAnimal> animals, List<AnimalCandidate> population, int populationSize,
			float mutationRate, float mutationStrength)
		{
			while (animals.Count < populationSize)
			{
				AnimalCandidate parentA = SelectParent(random, population);
				AnimalCandidate parentB = SelectParent(random, population);

				SavedAnimal child = Crossover(random, parentA, parentB);

				Mutate(random, child, mutationRate, mutationStrength);

				animals.Add(child);
			}
		}

		private static AnimalCandidate SelectParent(Random random, List<AnimalCandidate> population)
		{
			float totalFitness = 0f;

			foreach (AnimalCandidate animal in population)
			{
				totalFitness += animal.Fitness;
			}

			if (totalFitness <= 0f)
			{
				return population[random.Next(population.Count)];
			}

			float roll = (float)random.NextDouble() * totalFitness;

			float accumulated = 0f;

			foreach (AnimalCandidate animal in population)
			{
				accumulated += animal.Fitness;

				if (accumulated >= roll)
				{
					return animal;
				}
			}

			return population[population.Count - 1];
		}

		private static SavedAnimal Crossover(Random random, AnimalCandidate parentA, AnimalCandidate parentB)
		{
			SavedAnimal child = new SavedAnimal();

			child.Brains = new float[parentA.Brains.Count][];

			foreach (KeyValuePair<BrainType, float[]> pair in parentA.Brains)
			{
				BrainType brainType = pair.Key;

				if (!parentB.Brains.TryGetValue(brainType, out float[] genesB))
				{
					genesB = pair.Value;
				}

				float[] genesA = pair.Value;
				float[] childGenes = new float[genesA.Length];

				int pivot = random.Next(0, genesA.Length);

				for (int i = 0; i < genesA.Length; i++)
				{
					if (i < pivot)
						childGenes[i] = genesA[i];
					else
						childGenes[i] = genesB[i];
				}

				child.Brains[(int)brainType] = childGenes;
			}

			return child;
		}

		private static SavedAnimal Crossover(Random random, SavedAnimal parentA, SavedAnimal parentB)
		{
			SavedAnimal child = new SavedAnimal();

			child.Brains = new float[parentA.Brains.Length][];

			for (int brainIndex = 0; brainIndex < parentA.Brains.Length; brainIndex++)
			{
				float[] genesA = parentA.Brains[brainIndex];
				float[] genesB = parentB.Brains[brainIndex];

				if (genesA == null)
				{
					continue;
				}

				if (genesB == null)
				{
					genesB = genesA;
				}

				float[] childGenes = new float[genesA.Length];

				int pivot = random.Next(genesA.Length);

				for (int i = 0; i < genesA.Length; i++)
				{
					childGenes[i] = i < pivot
						? genesA[i]
						: genesB[i];
				}

				child.Brains[brainIndex] = childGenes;
			}

			return child;
		}

		private static void Mutate(Random random, SavedAnimal animal, float mutationRate, float mutationStrength)
		{
			for (int brainIndex = 0; brainIndex < animal.Brains.Length; brainIndex++)
			{
				float[] genes = animal.Brains[brainIndex];

				if (genes == null)
				{
					continue;
				}

				for (int geneIndex = 0; geneIndex < genes.Length; geneIndex++)
				{
					if (random.NextDouble() < mutationRate)
					{
						float mutation =
							((float)random.NextDouble() * 2f - 1f) *
							mutationStrength;

						genes[geneIndex] += mutation;
					}
				}
			}
		}

		private struct ArchitectureGrowth
		{
			public int BrainIndex;
			public GrowthType Type;
			public int LayerIndex;
			public int AddedNeurons;
		}

		private enum GrowthType
		{
			AddNeuron,
			AddLayer
		}
	}
}