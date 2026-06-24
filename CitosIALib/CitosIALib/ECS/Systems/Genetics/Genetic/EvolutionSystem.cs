using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class EvolutionSystem : ECSSystem
	{
		private const int ELITE_COUNT = 4;

		private ConcurrentDictionary<uint, SimulationComponent> simulationComponents;
		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, GenomeComponent> genomeComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, NeuralNetworkDefinitionComponent> definitionComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			simulationComponents = EcsManager.GetComponents<SimulationComponent>();
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			genomeComponents = EcsManager.GetComponents<GenomeComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			definitionComponents = EcsManager.GetComponents<NeuralNetworkDefinitionComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, SimulationComponent> simPair in simulationComponents)
			{
				SimulationComponent simulation = simPair.Value;

				if (simulation.State != SimulationState.Evolve)
				{
					continue;
				}

				simulation.RabbitData = EvolutionUtility.EvolveSpecies(EntityType.Rabbit, brainComponents, genomeComponents, fitnessComponents,
					definitionComponents);

				simulation.LionData = EvolutionUtility.EvolveSpecies(EntityType.Lion, brainComponents, genomeComponents, fitnessComponents,
					definitionComponents);

				simulation.State = SimulationState.Save;
			}
		}

		public override void PostExecute(float deltaTime)
		{
			simulationComponents = null;
			brainComponents = null;
			genomeComponents = null;
			fitnessComponents = null;
			definitionComponents = null;
		}

		public override void Dispose() { }
	}
}