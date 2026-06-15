using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class GeneticAlgorithmSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, GenomeComponent> genomeComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, GenerationComponent> generationComponents;

		private readonly Random random = new Random();

		private const float MUTATION_CHANCE = 0.10f;
		private const float MUTATION_STRENGTH = 0.25f;
		private const int ELITE_COUNT = 2;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			genomeComponents = EcsManager.GetComponents<GenomeComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			generationComponents = EcsManager.GetComponents<GenerationComponent>();
		}

		public override void Execute(float deltaTime)
		{
		}

		public void EvolvePopulation(BrainType brainType)
		{
			List<uint> population = GetPopulation(brainType);

			if (population.Count <= ELITE_COUNT)
			{
				return;
			}

			population.Sort(CompareFitnessDescending);

			List<float[]> nextGeneration =
				new List<float[]>(population.Count);

			for (int i = 0; i < ELITE_COUNT; i++)
			{
				uint eliteEntity = population[i];
				float[] eliteGenes = (float[])genomeComponents[eliteEntity].Genes.Clone();
				nextGeneration.Add(eliteGenes);
			}

			while (nextGeneration.Count < population.Count)
			{
				uint parentA = TournamentSelection(population);
				uint parentB = TournamentSelection(population);

				float[] child = Crossover(genomeComponents[parentA].Genes, genomeComponents[parentB].Genes);

				Mutate(child);
				nextGeneration.Add(child);
			}

			for (int i = 0; i < population.Count; i++)
			{
				uint entity = population[i];
				genomeComponents[entity].Genes = nextGeneration[i];
				fitnessComponents[entity].Value = 0f;
				generationComponents[entity].Generation++;
			}
		}

		private List<uint> GetPopulation(BrainType brainType)
		{
			List<uint> result = new List<uint>();

			foreach (KeyValuePair<uint, BrainComponent> pair in brainComponents)
			{
				if (pair.Value.Type != brainType)
				{
					continue;
				}

				if (!fitnessComponents.TryGetValue(pair.Key, out FitnessComponent fitness))
				{
					continue;
				}

				if (!fitness.Alive)
				{
					continue;
				}

				result.Add(pair.Key);
			}

			return result;
		}

		private int CompareFitnessDescending(uint a, uint b)
		{
			float fitnessA = fitnessComponents[a].Value;
			float fitnessB = fitnessComponents[b].Value;

			return fitnessB.CompareTo(fitnessA);
		}

		private uint TournamentSelection(List<uint> population)
		{
			uint best = population[random.Next(population.Count)];
			float bestFitness = fitnessComponents[best].Value;

			for (int i = 0; i < 3; i++)
			{
				uint challenger = population[random.Next(population.Count)];
				float challengerFitness = fitnessComponents[challenger].Value;

				if (challengerFitness > bestFitness)
				{
					best = challenger;
					bestFitness = challengerFitness;
				}
			}

			return best;
		}

		private float[] Crossover(float[] parentA, float[] parentB)
		{
			float[] child = new float[parentA.Length];

			for (int i = 0; i < child.Length; i++)
			{
				child[i] = random.NextDouble() < 0.5 ? parentA[i] : parentB[i];
			}

			return child;
		}

		private void Mutate(float[] genes)
		{
			for (int i = 0; i < genes.Length; i++)
			{
				if (random.NextDouble() > MUTATION_CHANCE)
				{
					continue;
				}

				float mutation = (float)(random.NextDouble() * 2.0 - 1.0);
				genes[i] += mutation * MUTATION_STRENGTH;
			}
		}

		public override void PostExecute(float deltaTime)
		{
			brainComponents = null;
			genomeComponents = null;
			fitnessComponents = null;
			generationComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}