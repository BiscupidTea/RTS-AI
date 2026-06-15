using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitEscapeSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, RabbitBrainComponent> rabbitBrainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;

		private ConcurrentDictionary<uint, GridGraphComponent> graphComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			rabbitBrainComponents = EcsManager.GetComponents<RabbitBrainComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
			graphComponents = EcsManager.GetComponents<GridGraphComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			GridGraphComponent graph = null;

			foreach (KeyValuePair<uint, GridGraphComponent> pair in graphComponents)
			{
				graph = pair.Value;
				break;
			}

			if (graph == null)
			{
				return;
			}

			Parallel.ForEach(rabbitBrainComponents, pair =>
			{
				uint rabbitEntity = pair.Key;
				RabbitBrainComponent rabbitBrain = pair.Value;

				if (!fsmComponents.TryGetValue(rabbitEntity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Escape || fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (!outputComponents.TryGetValue(rabbitBrain.EscapeBrain, out NeuralOutputComponent outputs))
				{
					return;
				}

				if (outputs.Values == null || outputs.Values.Length < 3)
				{
					return;
				}

				if (!positionComponents.TryGetValue(rabbitEntity, out PositionComponent<CoordinateType> position))
				{
					return;
				}

				if (!movementComponents.TryGetValue(rabbitEntity, out MovementComponent<CoordinateType> movement))
				{
					return;
				}

				float dirX = outputs.Values[0];
				float dirY = outputs.Values[1];

				CoordinateType direction = new CoordinateType();
				direction.Set(dirX, dirY);

				direction = direction.Normalize();

				float distance = ((outputs.Values[2] + 1f) * 0.5f) * 20f;

				float targetX = position.Position.X + direction.X * distance;
				float targetY = position.Position.Y + direction.Y * distance;

				int gridX = (int)(targetX / graph.NodeGap);
				int gridY = (int)(targetY / graph.NodeGap);

				gridX = Math.Clamp(gridX, 0, graph.Width - 1);
				gridY = Math.Clamp(gridY, 0, graph.Height - 1);

				if (!GraphUtility.TryGetNode(graph, gridX, gridY, out uint targetNode))
				{
					return;
				}

				movement.TargetId = targetNode;

				fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			rabbitBrainComponents = null;
			outputComponents = null;
			positionComponents = null;
			movementComponents = null;
			graphComponents = null;
			fsmComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}