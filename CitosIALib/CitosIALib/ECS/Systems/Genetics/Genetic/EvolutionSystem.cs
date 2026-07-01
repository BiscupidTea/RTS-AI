using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class EvolutionSystem : ECSSystem
	{
		private SaveSystem saveSystem => ServiceProvider.Instance.GetService<SaveSystem>();

		private ConcurrentDictionary<uint, SimulationComponent> simulationComponents;

		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, GenomeComponent> genomeComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, NeuralNetworkDefinitionComponent> definitionComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			simulationComponents = EcsManager.GetComponents<SimulationComponent>();
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			genomeComponents = EcsManager.GetComponents<GenomeComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			definitionComponents = EcsManager.GetComponents<NeuralNetworkDefinitionComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, SimulationComponent> pair in simulationComponents)
			{
				SimulationComponent simulation = pair.Value;

				if (simulation.State != SimulationState.Evolve)
				{
					continue;
				}

				Evolve(EntityType.Rabbit, simulation, EvolutionSettings.TotalRabbitPopulation, EvolutionSettings.EliteRabbitCount,
					EvolutionSettings.StagnationWindow, EvolutionSettings.ExtinctionRollbackPercentage);
				Evolve(EntityType.Lion, simulation, EvolutionSettings.TotalLionPopulation, EvolutionSettings.EliteLionCount,
					EvolutionSettings.StagnationWindow, EvolutionSettings.ExtinctionRollbackPercentage);

				simulation.State = SimulationState.Delete;
			}
		}

		private void Evolve(EntityType species, SimulationComponent simulation, int totalPopulation, int eliteCount, int stagnationWindow,
			float extinctionRollbackPercentage)
		{
			List<AnimalCandidate> population = CollectPopulation(species);

			SpeciesGenerationData previousGeneration = saveSystem.LoadGeneration(species, simulation.Generation);

			SpeciesGenerationData rescueGeneration = saveSystem.LoadRescueGeneration(species, simulation.Generation, extinctionRollbackPercentage);

			float[] fitnessHistory = saveSystem.LoadAverageFitnessHistory(species, simulation.Generation, stagnationWindow);

			SpeciesGenerationData nextGeneration =
				EvolutionUtility.Evolve(population, previousGeneration, rescueGeneration, fitnessHistory, totalPopulation, eliteCount);

			saveSystem.SaveGeneration(nextGeneration);
		}

		private List<AnimalCandidate> CollectPopulation(EntityType species)
		{
			List<AnimalCandidate> animals = new List<AnimalCandidate>();

			foreach (uint entity in EcsManager.GetEntitiesByType(species))
			{
				if (!entityThinkingComponents.TryGetValue(entity, out EntityThinkingComponent entityThinking))
				{
					continue;
				}

				if (!fitnessComponents.TryGetValue(entity, out FitnessComponent fitness))
				{
					continue;
				}
				else
				{
					if (!fitness.Alive)
					{
						continue;
					}
				}

				AnimalCandidate candidate = new AnimalCandidate();
				candidate.Fitness = fitness.Value;

				for (int i = 0; i < entityThinking.Brains.Length; i++)
				{
					uint brainEntity = entityThinking.Brains[i];

					if (brainEntity == 0)
					{
						continue;
					}

					if (!genomeComponents.TryGetValue(brainEntity, out GenomeComponent genome))
					{
						throw new ArgumentNullException();
					}

					candidate.Brains.Add((BrainType)i, (float[])genome.Genes.Clone());
				}

				animals.Add(candidate);
			}

			return animals;
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			simulationComponents = null;
			brainComponents = null;
			genomeComponents = null;
			fitnessComponents = null;
			definitionComponents = null;
		}

		public override void Dispose() { }
	}
}