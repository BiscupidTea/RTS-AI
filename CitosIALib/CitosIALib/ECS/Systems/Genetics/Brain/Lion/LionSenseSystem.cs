using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class LionSenseSystem : ECSSystem
	{
		private const float MaxSenseDistance = 50f;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, LionSenseComponent> lionSenseComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;

		private List<uint> rabbitEntities;
		private List<uint> caravanEntities;

		public override void Initialize()
		{
			rabbitEntities = new List<uint>();
			caravanEntities = new List<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			lionSenseComponents = EcsManager.GetComponents<LionSenseComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();

			// rabbitEntities = EcsManager.GetEntitiesByType(EntityType.Rabbit);
			// caravanEntities = EcsManager.GetEntitiesByType(EntityType.Caravan);
		}

		public override void Execute(float deltaTime)
		{
			// Parallel.ForEach(lionSenseComponents, pair =>
			// {
			// 	if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> position))
			// 	{
			// 		return;
			// 	}
			//
			// 	LionSenseComponent sense = pair.Value;
			//
			// 	sense.NearestRabbitEntity = GetNearestEntity(position, rabbitEntities, EntityType.Rabbit);
			// 	sense.NearestCaravanEntity = GetNearestEntity(position, caravanEntities, EntityType.Caravan);
			//
			// 	sense.NearestRabbit = GetNormalizedDistance(position, sense.NearestRabbitEntity);
			// 	sense.NearestCaravan = GetNormalizedDistance(position, sense.NearestCaravanEntity);
			// });
		}

		private uint GetNearestEntity(PositionComponent<CoordinateType> selfPosition, List<uint> entities, EntityType entityType)
		{
			float nearestDistance = float.MaxValue;
			uint nearestEntity = 0;

			for (int i = 0; i < entities.Count; i++)
			{
				uint entity = entities[i];

				if (!IsValidTarget(entity, entityType))
				{
					continue;
				}

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> position))
				{
					continue;
				}

				float dx = selfPosition.Position.X - position.Position.X;
				float dy = selfPosition.Position.Y - position.Position.Y;

				float distance = dx * dx + dy * dy;

				if (distance < nearestDistance)
				{
					nearestDistance = distance;
					nearestEntity = entity;
				}
			}

			return nearestEntity;
		}

		private bool IsValidTarget(uint entity, EntityType entityType)
		{
			switch (entityType)
			{
				case EntityType.Rabbit:

					if (!fitnessComponents.TryGetValue(entity, out FitnessComponent rabbitFitness))
					{
						return false;
					}

					return rabbitFitness.Alive;

				case EntityType.Caravan:

					if (!inventoryComponents.TryGetValue(entity, out InventoryComponent inventory))
					{
						return false;
					}

					return inventory.Food > 0;
			}

			return true;
		}

		private float GetNormalizedDistance(PositionComponent<CoordinateType> selfPosition, uint targetEntity)
		{
			if (targetEntity == 0)
			{
				return 0f;
			}

			if (!positionComponents.TryGetValue(targetEntity, out PositionComponent<CoordinateType> targetPosition))
			{
				return 0f;
			}

			float distance = selfPosition.Position.DistanceTo(targetPosition.Position);

			return 1f - MathF.Min(distance / MaxSenseDistance, 1f);
		}

		public override void PostExecute(float deltaTime)
		{
			positionComponents = null;
			lionSenseComponents = null;
			inventoryComponents = null;
			fitnessComponents = null;

			rabbitEntities = null;
			caravanEntities = null;
		}

		public override void Dispose()
		{
			positionComponents = null;
			lionSenseComponents = null;
			inventoryComponents = null;
			fitnessComponents = null;

			rabbitEntities = null;
			caravanEntities = null;
		}
	}
}