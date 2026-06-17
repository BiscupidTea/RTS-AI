using System;
using System.Collections.Generic;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.Genetics
{
	public sealed class GenerationManager : IService
	{
		public bool IsPersistance => false;

		private readonly GeneticSettings settings;

		private readonly Random random;

		public GenerationManager(GeneticSettings settings)
		{
			this.settings = settings;

			random = new Random();
		}

		public RabbitGenerationData EvolveRabbit(RabbitGenerationData current, RabbitFitnessData fitness)
		{
			RabbitGenerationData next = new RabbitGenerationData();

			next.Generation = current.Generation + 1;

			next.FSM = EvolveBrain(current.FSM, fitness.FSM);
			next.Escape = EvolveBrain(current.Escape, fitness.Escape);

			return next;
		}

		public LionGenerationData EvolveLion(LionGenerationData current, LionFitnessData fitness)
		{
			LionGenerationData next = new LionGenerationData();

			next.Generation = current.Generation + 1;
			next.FSM = EvolveBrain(current.FSM, fitness.FSM);

			return next;
		}

		private BrainGenerationData EvolveBrain(BrainGenerationData current, BrainFitnessData fitnessData)
		{
			List<RankedGenome> ranked = CreateRankedPopulation(current.Genomes, fitnessData.Fitness);
			
			ranked.Sort(CompareFitnessDescending);

			BrainGenerationData next = new BrainGenerationData();

			next.Layers = (int[])current.Layers.Clone();
			next.AverageFitness = CalculateAverageFitness(ranked);
			next.BestFitness = ranked.Count > 0 ? ranked[0].Fitness : 0f;

			next.StagnationGenerations = CalculateStagnation(current, next.BestFitness);

			List<SavedGenome> newPopulation = new List<SavedGenome>();

			CopyElites(ranked, newPopulation);

			float totalFitness = CalculateTotalFitness(ranked);

			while (newPopulation.Count < current.Genomes.Length)
			{
				SavedGenome parentA = SelectParent(ranked, totalFitness);
				SavedGenome parentB = SelectParent(ranked, totalFitness);
				SavedGenome child = CreateChild(parentA, parentB);

				newPopulation.Add(child);
			}

			next.Genomes = newPopulation.ToArray();

			return next;
		}

		private List<RankedGenome> CreateRankedPopulation(SavedGenome[] genomes, float[] fitness)
		{
			List<RankedGenome> result = new List<RankedGenome>();

			for (int i = 0; i < genomes.Length; i++)
			{
				RankedGenome genome = new RankedGenome();

				genome.Genome = genomes[i];
				genome.Fitness = fitness[i];
				result.Add(genome);
			}

			return result;
		}

		private void CopyElites(List<RankedGenome> ranked, List<SavedGenome> output)
		{
			int eliteCount = Math.Min(settings.EliteCount, ranked.Count);

			for (int i = 0; i < eliteCount; i++)
			{
				output.Add(CloneGenome(ranked[i].Genome));
			}
		}

		private SavedGenome CreateChild(SavedGenome parentA, SavedGenome parentB)
		{
			SavedGenome child = Crossover(parentA, parentB);
			Mutate(child);
			return child;
		}

		private SavedGenome Crossover(SavedGenome parentA, SavedGenome parentB)
		{
			int geneCount = parentA.Genes.Length;
			int pivot = random.Next(geneCount);

			SavedGenome child = new SavedGenome();

			child.Genes = new float[geneCount];

			for (int i = 0; i < pivot; i++)
			{
				child.Genes[i] = parentA.Genes[i];
			}

			for (int i = pivot; i < geneCount; i++)
			{
				child.Genes[i] = parentB.Genes[i];
			}

			return child;
		}

		private void Mutate(SavedGenome genome)
		{
			for (int i = 0; i < genome.Genes.Length; i++)
			{
				float chance = (float)random.NextDouble();

				if (chance > settings.MutationChance)
				{
					continue;
				}

				float mutation = RandomRange(-settings.MutationRate, settings.MutationRate);
				genome.Genes[i] += mutation;
			}
		}

		private SavedGenome SelectParent(List<RankedGenome> ranked, float totalFitness)
		{
			if (totalFitness <= 0f)
			{
				int index = random.Next(ranked.Count);
				return ranked[index].Genome;
			}

			float target = RandomRange(0f, totalFitness);
			float current = 0f;

			for (int i = 0; i < ranked.Count; i++)
			{
				current += MathF.Max(0f, ranked[i].Fitness);

				if (current >= target)
				{
					return ranked[i].Genome;
				}
			}

			return ranked[0].Genome;
		}

		private float CalculateTotalFitness(List<RankedGenome> ranked)
		{
			float total = 0f;

			for (int i = 0; i < ranked.Count; i++)
			{
				total += MathF.Max(0f, ranked[i].Fitness);
			}

			return total;
		}

		private float CalculateAverageFitness(List<RankedGenome> ranked)
		{
			if (ranked.Count == 0)
			{
				return 0f;
			}

			float total = 0f;

			for (int i = 0; i < ranked.Count; i++)
			{
				total += ranked[i].Fitness;
			}

			return total / ranked.Count;
		}

		private int CalculateStagnation(BrainGenerationData current, float bestFitness)
		{
			if (bestFitness > current.BestFitness)
			{
				return 0;
			}

			return current.StagnationGenerations + 1;
		}

		private SavedGenome CloneGenome(SavedGenome source)
		{
			SavedGenome clone = new SavedGenome();

			clone.Genes = new float[source.Genes.Length];

			Array.Copy(source.Genes, clone.Genes, source.Genes.Length);
			return clone;
		}

		private float RandomRange(float min, float max)
		{
			return (float)random.NextDouble() * (max - min) + min;
		}

		private int CompareFitnessDescending(RankedGenome a, RankedGenome b)
		{
			if (a.Fitness > b.Fitness)
			{
				return -1;
			}

			if (a.Fitness < b.Fitness)
			{
				return 1;
			}

			return 0;
		}
	}
}