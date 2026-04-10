using System;
using System.Collections.Generic;
using CitosIALib.Brains;

namespace CitosIALib
{
	[Serializable]
	public class GeneticAlgorithm
	{
		private static Random random = new Random();

		public static Genome[] Epoch(Genome[] oldGenomes, GeneticData data)
		{
			List<Genome> population = new List<Genome>();
			List<Genome> newPopulation = new List<Genome>();

			population.AddRange(oldGenomes);
			population.Sort(Compare);

			float totalFitness = 0f;

			for (int i = 0; i < population.Count; i++)
			{
				totalFitness += population[i].fitness;
			}

			if (totalFitness <= data.totalFitness)
				data.generationStalled++;
			else
				data.generationStalled = 0;

			data.totalFitness = totalFitness;

			for (int i = 0; i < data.eliteCount; i++)
			{
				newPopulation.Add(population[i]);
			}

			while (newPopulation.Count < population.Count)
			{
				Genome mom = Roulette(population, totalFitness);
				Genome dad = Roulette(population, totalFitness);

				Genome child = CreateChild(mom, dad, data);
				newPopulation.Add(child);
			}

			data.lastGenome = newPopulation.ToArray();
			return data.lastGenome;
		}

		private static Genome CreateChild(Genome mom, Genome dad, GeneticData data)
		{
			Genome child = new Genome(mom.genome.Length);
			child.genome = new float[mom.genome.Length];

			for (int i = 0; i < child.genome.Length; i++)
			{
				child.genome[i] = random.NextDouble() < 0.5 ? mom.genome[i] : dad.genome[i];

				if (ShouldMutate(data.mutationChance))
				{
					child.genome[i] += RandomRange(-data.mutationRate, data.mutationRate);
				}
			}

			return child;
		}

		public static void AddNeurons(GeneticData data)
		{
			int layerIndex = RandomRangeInt(1, data.BrainLayers.Length - 2);
			data.BrainLayers[layerIndex] += 1;
			data.WeightsCount = GeneticData.CalculateWeights(data.BrainLayers);
		}

		public static void AddLayer(GeneticData data)
		{
			int insertIndex = RandomRangeInt(1, data.BrainLayers.Length - 1);
			int newNeuronCount = RandomRangeInt(2, 5);

			int[] newLayers = new int[data.BrainLayers.Length + 1];

			for (int i = 0; i < insertIndex; i++)
				newLayers[i] = data.BrainLayers[i];

			newLayers[insertIndex] = newNeuronCount;

			for (int i = insertIndex; i < data.BrainLayers.Length; i++)
				newLayers[i + 1] = data.BrainLayers[i];

			data.BrainLayers = newLayers;
			data.WeightsCount = GeneticData.CalculateWeights(newLayers);
		}

		public static float[] ResizeGenome(float[] oldGenome, int newSize)
		{
			float[] newGenome = new float[newSize];

			int min = oldGenome.Length < newSize ? oldGenome.Length : newSize;

			for (int i = 0; i < min; i++)
			{
				newGenome[i] = oldGenome[i];
			}

			for (int i = min; i < newSize; i++)
			{
				newGenome[i] = RandomRange(-1f, 1f);
			}

			return newGenome;
		}

		private static Genome Roulette(List<Genome> population, float totalFitness)
		{
			float value = RandomRange(0f, totalFitness);
			float sum = 0f;

			for (int i = 0; i < population.Count; i++)
			{
				sum += population[i].fitness;

				if (sum >= value)
					return population[i];
			}

			return population[0];
		}

		private static bool ShouldMutate(float chance)
		{
			return RandomRange(0f, 1f) < chance;
		}

		public static bool RandomBool()
		{
			return random.NextDouble() < 0.5;
		}

		private static float RandomRange(float min, float max)
		{
			return (float)(random.NextDouble() * (max - min) + min);
		}

		private static int RandomRangeInt(int min, int max)
		{
			return random.Next(min, max);
		}

		private static int Compare(Genome a, Genome b)
		{
			if (a.fitness > b.fitness) return -1;
			if (a.fitness < b.fitness) return 1;
			return 0;
		}
	}
}