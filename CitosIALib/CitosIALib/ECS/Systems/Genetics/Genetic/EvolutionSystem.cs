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
		
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;
		
		private ConcurrentDictionary<uint, GenomeComponent> genomeComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			simulationComponents = EcsManager.GetComponents<SimulationComponent>();
			genomeComponents = EcsManager.GetComponents<GenomeComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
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

				Log.LogMessage("Simulation Evolve");

				Evolve(EntityType.Rabbit, simulation.RabbitGeneration, EvolutionSettings.TotalRabbitPopulation, EvolutionSettings.EliteRabbitCount,
					EvolutionSettings.StagnationWindow, EvolutionSettings.ExtinctionRollbackPercentage);
				Evolve(EntityType.Lion, simulation.LionGeneration, EvolutionSettings.TotalLionPopulation, EvolutionSettings.EliteLionCount,
					EvolutionSettings.StagnationWindow, EvolutionSettings.ExtinctionRollbackPercentage);

				simulation.RabbitGeneration++;
				simulation.LionGeneration++;
				simulation.State = SimulationState.Delete;
			}
		}

		private void Evolve(EntityType species, int currentGeneration, int totalPopulation, int eliteCount, int stagnationWindow,
			float extinctionRollbackPercentage)
		{
			List<AnimalCandidate> population = CollectPopulation(species);

			SpeciesGenerationData previousGeneration = saveSystem.LoadGeneration(species, currentGeneration);

			SpeciesGenerationData rescueGeneration = saveSystem.LoadRescueGeneration(species, currentGeneration, extinctionRollbackPercentage);

			float[] fitnessHistory = saveSystem.LoadAverageFitnessHistory(species, currentGeneration, stagnationWindow);

			SpeciesGenerationData nextGeneration =
				EvolutionUtility.Evolve(population, previousGeneration, rescueGeneration, fitnessHistory, totalPopulation, eliteCount);

			saveSystem.SaveGeneration(nextGeneration);
		}

		private List<AnimalCandidate> CollectPopulation(EntityType species)
		{
			List<AnimalCandidate> animals = new List<AnimalCandidate>();

			IEnumerable<uint> entities = EcsManager.GetEntitiesWithComponents(
				typeof(EntityTypeComponent),
				typeof(EntityThinkingComponent),
				typeof(FitnessComponent));

			foreach (uint entity in entities)
			{
				EntityTypeComponent entityType = entityTypeComponents[entity];

				if (entityType.EntityType != species)
				{
					continue;
				}

				FitnessComponent fitness = fitnessComponents[entity];

				if (!fitness.Alive)
				{
					continue;
				}

				EntityThinkingComponent entityThinking = entityThinkingComponents[entity];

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
			entityTypeComponents = null;
			entityThinkingComponents = null;
			simulationComponents = null;
			genomeComponents = null;
			fitnessComponents = null;
		}

		public override void Dispose() { }
	}
}