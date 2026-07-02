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
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypesComponents;
		private ConcurrentDictionary<uint, RabbitSenseComponent> rabbitSenseComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;
		private ConcurrentDictionary<uint, GridGraphComponent> graphComponents;

		private ConcurrentDictionary<uint, EscapeStateComponent<CoordinateType>> escapeStateComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			entityTypesComponents = EcsManager.GetComponents<EntityTypeComponent>();
			rabbitSenseComponents = EcsManager.GetComponents<RabbitSenseComponent>();
			
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();

			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
			graphComponents = EcsManager.GetComponents<GridGraphComponent>();
			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();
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

			Parallel.ForEach(entityThinkingComponents, pair =>
			{
				uint entity = pair.Key;

				if (!entityTypesComponents.TryGetValue(entity, out EntityTypeComponent entityType))
				{
					return;
				}

				if (entityType.EntityType != EntityType.Rabbit)
				{
					return;
				}

				if (!brainComponents.TryGetValue(pair.Value.Brains[(int)BrainType.Escape], out BrainComponent escapeBrain))
				{
					return;
				}

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Escape || fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (!outputComponents.TryGetValue(escapeBrain.EntityOwnerID, out NeuralOutputComponent outputs))
				{
					return;
				}

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> position))
				{
					return;
				}

				if (!movementComponents.TryGetValue(entity, out MovementComponent<CoordinateType> movement))
				{
					return;
				}

				if (!escapeStateComponents.TryGetValue(entity, out EscapeStateComponent<CoordinateType> state))
				{
					return;
				}
				
				if (!rabbitSenseComponents.TryGetValue(entity, out RabbitSenseComponent sense))
				{
					return;
				}

				CoordinateType direction = new CoordinateType();
				direction.Set(outputs.Values[0], outputs.Values[1]);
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

				state.PreviousPosition = position.Position;
				state.PreviousThreat = sense.NearestDeadTree;
				state.PendingEvaluation = true;

				movement.TargetId = targetNode;
				fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;
			rabbitSenseComponents = null;
			brainComponents = null;
			outputComponents = null;
			positionComponents = null;
			movementComponents = null;
			graphComponents = null;
			fsmComponents = null;
			escapeStateComponents = null;
		}

		public override void Dispose() { }
	}
}