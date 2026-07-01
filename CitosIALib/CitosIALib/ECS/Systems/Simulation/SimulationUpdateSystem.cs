using System.Collections.Concurrent;
using System.Collections.Generic;
using CitosIALib.ECS.Components;

namespace CitosIALib.ECS.Systems
{
	public sealed class SimulationUpdateSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, SimulationComponent> simulationComponents;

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

				if (simulation.State != SimulationState.Update)
				{
					continue;
				}

				simulation.CurrentTime += deltaTime;

				if (simulation.CurrentTime < simulation.SimulationDuration)
				{
					continue;
				}

				simulation.CurrentTime = 0;
				simulation.State = SimulationState.End;
			}
		}

		public override void PostExecute(float deltaTime)
		{
			simulationComponents = null;
		}

		public override void Dispose() { }
	}
}