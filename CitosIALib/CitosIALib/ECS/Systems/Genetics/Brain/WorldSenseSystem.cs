using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class WorldSenseSystem : ECSSystem
	{
		private const float MaxSenseDistance = 50f;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, RabbitSenseComponent> rabbitSenseComponents;
		private ConcurrentDictionary<uint, LionSenseComponent> lionSenseComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;

		private List<uint> lionEntities;
		private List<uint> rabbitEntities;
		private List<uint> caravanEntities;
		private List<uint> deadTreeEntities;

		public override void Initialize()
		{
			lionEntities = new List<uint>();
			rabbitEntities = new List<uint>();
			caravanEntities = new List<uint>();
			deadTreeEntities = new List<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			rabbitSenseComponents = EcsManager.GetComponents<RabbitSenseComponent>();
			lionSenseComponents = EcsManager.GetComponents<LionSenseComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();

			lionEntities = EcsManager.GetEntitiesByType(EntityType.Lion);
			rabbitEntities = EcsManager.GetEntitiesByType(EntityType.Rabbit);
			caravanEntities = EcsManager.GetEntitiesByType(EntityType.Caravan);
			deadTreeEntities = EcsManager.GetEntitiesByType(EntityType.DeadTree);
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(rabbitSenseComponents, pair =>
			{
				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> position))
				{
					return;
				}

				RabbitSenseComponent sense = pair.Value;

				uint nearestLion = GetNearestEntity(position, lionEntities, EntityType.Lion);
				uint nearestDeadTree = GetNearestEntity(position, deadTreeEntities, EntityType.DeadTree);

				sense.NearestLion = GetNormalizedDistance(position, nearestLion);
				sense.NearestDeadTree = GetNormalizedDistance(position, nearestDeadTree);

				GetDirection(position, nearestLion, out sense.DirectionX, out sense.DirectionY);
			});

			Parallel.ForEach(lionSenseComponents, pair =>
			{
				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> position))
				{
					return;
				}

				LionSenseComponent sense = pair.Value;

				sense.NearestRabbitEntity = GetNearestEntity(position, rabbitEntities, EntityType.Rabbit);
				sense.NearestCaravanEntity = GetNearestEntity(position, caravanEntities, EntityType.Caravan);

				sense.NearestRabbit = GetNormalizedDistance(position, sense.NearestRabbitEntity);
				sense.NearestCaravan = GetNormalizedDistance(position, sense.NearestCaravanEntity);
			});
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

				float distance = selfPosition.Position.DistanceTo(position.Position);

				if (distance < nearestDistance)
				{
					nearestDistance = distance;
					nearestEntity = entity;
				}
			}

			return nearestEntity;
		}

		private bool IsValidTarget(uint entity, EntityType type)
		{
			switch (type)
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

		private void GetDirection(PositionComponent<CoordinateType> selfPosition, uint targetEntity, out float x, out float y)
		{
			x = 0f;
			y = 0f;

			if (targetEntity == 0)
			{
				return;
			}

			if (!positionComponents.TryGetValue(targetEntity, out PositionComponent<CoordinateType> targetPosition))
			{
				return;
			}

			CoordinateType direction = targetPosition.Position.Subtract(selfPosition.Position);
			direction = direction.Normalize();

			x = direction.X;
			y = direction.Y;
		}

		public override void PostExecute(float deltaTime)
		{
			positionComponents = null;
			rabbitSenseComponents = null;
			lionSenseComponents = null;
			inventoryComponents = null;
			fitnessComponents = null;

			lionEntities = null;
			rabbitEntities = null;
			caravanEntities = null;
			deadTreeEntities = null;
		}

		public override void Dispose() { }
	}
}