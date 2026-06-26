using System;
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
		
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, EscapeStateComponent<CoordinateType>> escapeStateComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			entityTypesComponents = EcsManager.GetComponents<EntityTypeComponent>();
			
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityThinkingComponents, pair =>
			{
				uint entity = pair.Key;

				if (entityTypesComponents.TryGetValue(entity, out EntityTypeComponent type))
				{
					if (type.EntityType != EntityType.Rabbit)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (!fitnessComponents.TryGetValue(entity, out FitnessComponent fitness))
				{
					return;
				}

				if (!escapeStateComponents.TryGetValue(entity, out EscapeStateComponent<CoordinateType> state))
				{
					return;
				}

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> position))
				{
					return;
				}

				if (!state.PendingEvaluation)
				{
					return;
				}

				float currentThreat = GetThreat(position);

				float reward = 0f;

				reward -= currentThreat * 0.2f;
				reward += (state.PreviousThreat - currentThreat) * 1.0f;

				if (state.PreviousPosition.DistanceTo(position.Position) < 0.01f)
				{
					reward -= 0.05f;
				}

				fitness.Value += reward;
				state.PendingEvaluation = false;
			});
		}

		private float GetThreat(PositionComponent<CoordinateType> position)
		{
			float nearest = float.MaxValue;

			foreach (KeyValuePair<uint, EntityTypeComponent> pair in entityTypesComponents)
			{
				if (pair.Value.EntityType != EntityType.Lion)
				{
					continue;
				}

				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> lionPos))
				{
					continue;
				}

				float d = position.Position.DistanceTo(lionPos.Position);

				if (d < nearest)
				{
					nearest = d;
				}
			}

			const float maxDistance = 50f;
			return 1f - MathF.Min(nearest / maxDistance, 1f);
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;
			fitnessComponents = null;
			escapeStateComponents = null;
			positionComponents = null;
		}

		public override void Dispose() { }
	}
}