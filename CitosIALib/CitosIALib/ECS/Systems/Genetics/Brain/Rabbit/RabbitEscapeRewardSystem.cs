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
		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, EscapeStateComponent<CoordinateType>> escapeStateComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			escapeStateComponents = EcsManager.GetComponents<EscapeStateComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(brainComponents, pair =>
			{
				uint brainEntity = pair.Key;
				BrainComponent brain = pair.Value;

				if (brain.Type != BrainType.Escape)
				{
					return;
				}

				uint owner = brain.OwnerEntity;

				if (!fitnessComponents.TryGetValue(owner, out FitnessComponent fitness))
				{
					return;
				}

				if (!escapeStateComponents.TryGetValue(owner, out EscapeStateComponent<CoordinateType> state))
				{
					return;
				}

				if (!positionComponents.TryGetValue(owner, out PositionComponent<CoordinateType> position))
				{
					return;
				}
				
				if (!state.PendingEvaluation)
				{
					return;
				}

				float currentThreat = GetThreat(owner, position);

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

		private float GetThreat(uint owner, PositionComponent<CoordinateType> position)
		{
			float nearest = float.MaxValue;

			foreach (KeyValuePair<uint, BrainComponent> pair in brainComponents)
			{
				if (pair.Value.Species != EntityType.Lion)
				{
					continue;
				}
				
				if (!positionComponents.TryGetValue(pair.Value.OwnerEntity, out PositionComponent<CoordinateType> lionPos))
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
			fitnessComponents = null;
			escapeStateComponents = null;
			positionComponents = null;
		}

		public override void Dispose() { }
	}
}