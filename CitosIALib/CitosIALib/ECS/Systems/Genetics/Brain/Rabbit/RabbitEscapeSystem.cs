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
		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;
		private ConcurrentDictionary<uint, GridGraphComponent> graphComponents;

		private ConcurrentDictionary<uint, EscapeStateComponent<CoordinateType>> escapeStateComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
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

			Parallel.ForEach(brainComponents, pair =>
			{
				uint brainEntity = pair.Key;
				BrainComponent brain = pair.Value;

				if (brain.Type != BrainType.Escape)
				{
					return;
				}

				uint owner = brain.OwnerEntity;

				if (!fsmComponents.TryGetValue(owner, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Escape ||
				    fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (!outputComponents.TryGetValue(brainEntity, out NeuralOutputComponent outputs))
				{
					return;
				}

				if (!positionComponents.TryGetValue(owner, out PositionComponent<CoordinateType> position))
				{
					return;
				}

				if (!movementComponents.TryGetValue(owner, out MovementComponent<CoordinateType> movement))
				{
					return;
				}

				if (!escapeStateComponents.TryGetValue(owner, out EscapeStateComponent<CoordinateType> state))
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
				state.PreviousThreat = GetThreat(position, brainComponents, positionComponents);
				state.PendingEvaluation = true;
				
				movement.TargetId = targetNode;
				fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
			});
		}

		private float GetThreat(PositionComponent<CoordinateType> position, ConcurrentDictionary<uint, BrainComponent> brains,
			ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positions)
		{
			float nearest = float.MaxValue;

			foreach (KeyValuePair<uint, BrainComponent> pair in brains)
			{
				if (pair.Value.Species != EntityType.Lion)
				{
					continue;
				}

				if (!positions.TryGetValue(pair.Value.OwnerEntity, out PositionComponent<CoordinateType> lionPos))
				{
					continue;
				}

				float d = position.Position.DistanceTo(lionPos.Position);

				if (d < nearest)
				{
					nearest = d;
				}
			}

			if (nearest == float.MaxValue)
			{
				return 0f;
			}

			const float maxDistance = 50f;
			return 1f - MathF.Min(nearest / maxDistance, 1f);
		}

		public override void PostExecute(float deltaTime)
		{
			brainComponents = null;
			outputComponents = null;
			positionComponents = null;
			movementComponents = null;
			graphComponents = null;
			fsmComponents = null;
			escapeStateComponents = null;
		}

		public override void Dispose()
		{
			throw new NotImplementedException();
		}
	}
}