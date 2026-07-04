using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitEscapeRewardSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypesComponents;
		private ConcurrentDictionary<uint, RabbitSenseComponent> rabbitSenseComponents;

		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, EscapeStateComponent<CoordinateType>> escapeStateComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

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

			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();

			foreach (KeyValuePair<uint, EntityThinkingComponent> pair in entityThinkingComponents)
			{
				uint entity = pair.Key;

				if (!entityTypesComponents.TryGetValue(entity, out EntityTypeComponent type) ||
				    type.EntityType != EntityType.Rabbit)
				{
					continue;
				}

				if (!fitnessComponents.ContainsKey(entity))
				{
					continue;
				}

				if (!escapeStateComponents[entity].PendingEvaluation)
				{
					continue;
				}

				if (!positionComponents.ContainsKey(entity))
				{
					continue;
				}

				if (!rabbitSenseComponents.ContainsKey(entity))
				{
					continue;
				}

				entityExecute.Add(entity);
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityExecute, pair =>
			{
				uint Entity() => pair;

				FitnessComponent Fitness() => fitnessComponents[Entity()];
				EscapeStateComponent<CoordinateType> EscapeState() => escapeStateComponents[Entity()];
				PositionComponent<CoordinateType> Position() => positionComponents[Entity()];
				RabbitSenseComponent Sense() => rabbitSenseComponents[Entity()];

				float currentThreat = Sense().NearestDeadTree;

				float reward = 0f;

				reward -= currentThreat * 0.2f;
				reward += (EscapeState().PreviousThreat - currentThreat);

				if (EscapeState().PreviousPosition.DistanceTo(Position().Position) < 0.01f)
				{
					reward -= 0.05f;
				}

				Fitness().Value += reward;
				EscapeState().PendingEvaluation = false;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;
			rabbitSenseComponents = null;
			fitnessComponents = null;
			escapeStateComponents = null;
			positionComponents = null;

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;
			rabbitSenseComponents = null;
			fitnessComponents = null;
			escapeStateComponents = null;
			positionComponents = null;

			entityExecute = null;
		}
	}
}