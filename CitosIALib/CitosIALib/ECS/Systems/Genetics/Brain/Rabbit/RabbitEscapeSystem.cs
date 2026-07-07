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

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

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

			foreach (KeyValuePair<uint, EntityThinkingComponent> pair in entityThinkingComponents)
			{
				uint entity = pair.Key;

				EntityTypeComponent entityType() => entityTypesComponents[entity];
				FSMComponent fsm() => fsmComponents[entity];

				if (entityType().EntityType != EntityType.Rabbit)
				{
					return;
				}

				if (fsm().currentBehaviour != Behaviours.Escape || fsm().transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}
				
				entityExecute.Add(entity);
			}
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

			Parallel.ForEach(entityExecute, pair =>
			{
				uint Entity() => pair;

				EntityThinkingComponent EntityThink() => entityThinkingComponents[Entity()];
				BrainComponent escapeBrain() => brainComponents[EntityThink().Brains[(int)BrainType.Escape]];
				FSMComponent fsm() => fsmComponents[Entity()];
				NeuralOutputComponent outputs() => outputComponents[escapeBrain().EntityOwnerID];
				PositionComponent<CoordinateType> position() => positionComponents[Entity()];
				MovementComponent<CoordinateType> movement() => movementComponents[Entity()];
				EscapeStateComponent<CoordinateType> state() => escapeStateComponents[Entity()];
				RabbitSenseComponent sense() => rabbitSenseComponents[Entity()];

				CoordinateType direction = new CoordinateType();
				direction.Set(outputs().Values[0], outputs().Values[1]);

				float lengthSquared = direction.X * direction.X + direction.Y * direction.Y;

				if (lengthSquared < 0.0001f)
				{
					direction.Set(1f, 0f);
				}

				direction = direction.Normalize();

				direction = direction.Normalize();

				float distance = ((outputs().Values[2] + 1f) * 0.5f) * 20f;

				float targetX = position().Position.X + direction.X * distance;
				float targetY = position().Position.Y + direction.Y * distance;

				int gridX = (int)(targetX / graph.NodeGap);
				int gridY = (int)(targetY / graph.NodeGap);

				gridX = Math.Clamp(gridX, 0, graph.Width - 1);
				gridY = Math.Clamp(gridY, 0, graph.Height - 1);

				if (!GraphUtility.TryGetNode(graph, gridX, gridY, out uint targetNode))
				{
					return;
				}

				state().PreviousPosition = position().Position;
				state().PreviousThreat = sense().NearestDeadTree;
				state().PendingEvaluation = true;

				movement().TargetId = targetNode;
				fsm().transitionTransitionsFlag = TransitionsFlags.ToPathing;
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
			entityExecute.Clear();
		}

		public override void Dispose()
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
			entityExecute = null;
		}
	}
}