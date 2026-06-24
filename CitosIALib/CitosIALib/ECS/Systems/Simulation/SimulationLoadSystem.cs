using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Save;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class SimulationLoadSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, SimulationComponent> simulationComponents;
		private SaveSystem SaveSystem => ServiceProvider.Instance.GetService<SaveSystem>();

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			simulationComponents = EcsManager.GetComponents<SimulationComponent>();
		}

		public override void Execute(float deltaTime)
		{
			foreach (KeyValuePair<uint, SimulationComponent> pair in simulationComponents)
			{
				SimulationComponent simulation = pair.Value;

				if (simulation.State == SimulationState.NoLoadGenes)
				{
					simulation.RabbitData = null;
					simulation.LionData = null;

					simulation.State = SimulationState.Start;
				}

				if (simulation.State == SimulationState.LoadGenes)
				{
					int generation = simulation.Generation;

					if (SaveSystem.HasGeneration(EntityType.Rabbit, generation))
					{
						simulation.RabbitData = SaveSystem.LoadGeneration(EntityType.Rabbit, generation);
					}

					if (SaveSystem.HasGeneration(EntityType.Lion, generation))
					{
						simulation.LionData = SaveSystem.LoadGeneration(EntityType.Lion, generation);
					}

					simulation.State = SimulationState.Start;
				}

				if (simulation.State == SimulationState.Save)
				{
					// acá solo señalizás, no guardás directo
					simulation.State = SimulationState.Delete;
				}
			}
		}

		public override void PostExecute(float deltaTime)
		{
			simulationComponents = null;
		}

		public override void Dispose() { }
	}
}