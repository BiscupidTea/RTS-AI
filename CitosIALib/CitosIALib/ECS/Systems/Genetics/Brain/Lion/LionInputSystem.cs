using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class LionInputSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralInputComponent> inputComponents;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;


		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();

			brainComponents = EcsManager.GetComponents<BrainComponent>();
			inputComponents = EcsManager.GetComponents<NeuralInputComponent>();

			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityThinkingComponents, pair =>
			{
				uint entity = pair.Key;
				EntityThinkingComponent entityThinkingComponent = pair.Value;

				if (entityTypeComponents.TryGetValue(entity, out EntityTypeComponent type))
				{
					if (type.EntityType != EntityType.Lion)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (brainComponents.TryGetValue(entityThinkingComponent.brains[(int)BrainType.FSM], out BrainComponent fsmBrain))
				{
					if (fsmBrain.Type != BrainType.FSM)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (!inputComponents.TryGetValue(fsmBrain.EntityOwnerID, out NeuralInputComponent fsmBrainInput))
				{
					return;
				}

				FillFSM(entity, fsmBrainInput);
			});
		}

		private void FillFSM(uint lionEntity, NeuralInputComponent input)
		{
			float rabbitScore = GetNearestRabbitValue(lionEntity);
			float caravanScore = GetNearestCaravanValue(lionEntity);

			input.Values[0] = rabbitScore;
			input.Values[1] = caravanScore;
		}

		private float GetNearestRabbitValue(uint lionEntity)
		{
			if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPos))
			{
				return 0f;
			}

			float nearestDistance = float.MaxValue;

			foreach (KeyValuePair<uint, EntityTypeComponent> pair in entityTypeComponents)
			{
				if (pair.Value.EntityType != EntityType.Rabbit)
				{
					continue;
				}

				if (!fitnessComponents.TryGetValue(pair.Key, out FitnessComponent fitness))
				{
					continue;
				}

				if (!fitness.Alive)
				{
					continue;
				}

				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> rabbitPos))
				{
					continue;
				}

				float distance = lionPos.Position.DistanceTo(rabbitPos.Position);

				if (distance < nearestDistance)
				{
					nearestDistance = distance;
				}
			}

			if (nearestDistance == float.MaxValue)
			{
				return 0f;
			}

			const float maxDistance = 50f;
			float normalized = MathF.Min(nearestDistance / maxDistance, 1f);

			return 1f - normalized;
		}

		private float GetNearestCaravanValue(uint lionEntity)
		{
			if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPos))
			{
				return 0f;
			}

			float bestValue = 0f;

			foreach (KeyValuePair<uint, InventoryComponent> pair in inventoryComponents)
			{
				if (pair.Value.Food <= 0)
				{
					continue;
				}

				if (!entityTypeComponents.TryGetValue(pair.Key, out EntityTypeComponent type))
				{
					continue;
				}

				if (type.EntityType != EntityType.Caravan)
				{
					continue;
				}

				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> caravanPos))
				{
					continue;
				}

				float distance = lionPos.Position.DistanceTo(caravanPos.Position);

				const float maxDistance = 50f;

				float distanceScore = 1f - MathF.Min(distance / maxDistance, 1f);
				float foodScore = MathF.Min(pair.Value.Food / 100f, 1f);

				float value = distanceScore * foodScore;

				if (value > bestValue)
				{
					bestValue = value;
				}
			}

			return bestValue;
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			brainComponents = null;
			inputComponents = null;
			positionComponents = null;
			entityTypeComponents = null;
			inventoryComponents = null;
			fitnessComponents = null;
		}

		public override void Dispose() { }
	}
}