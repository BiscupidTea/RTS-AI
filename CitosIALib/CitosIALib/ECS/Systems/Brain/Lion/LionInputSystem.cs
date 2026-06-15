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
		private ConcurrentDictionary<uint, LionBrainComponent> lionBrainComponents;

		private ConcurrentDictionary<uint, NeuralInputComponent> inputComponents;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			lionBrainComponents = EcsManager.GetComponents<LionBrainComponent>();

			inputComponents = EcsManager.GetComponents<NeuralInputComponent>();

			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(lionBrainComponents, pair =>
			{
				uint lionEntity = pair.Key;
				LionBrainComponent lionBrain = pair.Value;

				FillFSMInputs(lionEntity, lionBrain.FSMBrain);
			});
		}

		private void FillFSMInputs(uint lionEntity, uint brainEntity)
		{
			if (!inputComponents.TryGetValue(brainEntity, out NeuralInputComponent inputs))
			{
				return;
			}

			float rabbitValue = GetNearestRabbitValue(lionEntity);
			float caravanValue = GetNearestCaravanValue(lionEntity);

			inputs.Values[0] = rabbitValue;
			inputs.Values[1] = caravanValue;
		}

		private float GetNearestRabbitValue(uint lionEntity)
		{
			if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPosition))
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

				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> rabbitPosition))
				{
					continue;
				}

				float distance = lionPosition.Position.DistanceTo(rabbitPosition.Position);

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

			float normalizedDistance = MathF.Min(nearestDistance / maxDistance, 1f);

			return 1f - normalizedDistance;
		}

		private float GetNearestCaravanValue(uint lionEntity)
		{
			if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPosition))
			{
				return 0f;
			}

			float bestValue = 0f;

			foreach (KeyValuePair<uint, InventoryComponent> pair in inventoryComponents)
			{
				InventoryComponent inventory = pair.Value;

				if (inventory.Food <= 0)
				{
					continue;
				}

				if (!entityTypeComponents.TryGetValue(pair.Key, out EntityTypeComponent entityType))
				{
					continue;
				}

				if (entityType.EntityType != EntityType.Caravan)
				{
					continue;
				}

				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> caravanPosition))
				{
					continue;
				}

				float distance = lionPosition.Position.DistanceTo(caravanPosition.Position);
				
				const float maxDistance = 50f;
				
				float distanceScore = 1f - MathF.Min(distance / maxDistance, 1f);
				float foodScore = MathF.Min(inventory.Food / 100f, 1f);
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
			lionBrainComponents = null;

			inputComponents = null;

			positionComponents = null;
			entityTypeComponents = null;
			inventoryComponents = null;
			fitnessComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}