using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitSenseSystem : ECSSystem
	{
		private const float MaxSenseDistance = 50f;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, RabbitSenseComponent> rabbitSenseComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;

		private List<uint> lionEntities;
		private List<uint> deadTreeEntities;

		public override void Initialize()
		{
			
			deadTreeEntities = new List<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			rabbitSenseComponents = EcsManager.GetComponents<RabbitSenseComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();

			// lionEntities = EcsManager.Lions;
			// deadTreeEntities = EcsManager.GetEntitiesByType(EntityType.DeadTree);
		}

		public override void Execute(float deltaTime)
		{
			// Parallel.ForEach(rabbitSenseComponents, pair =>
			// {
			// 	if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> position))
			// 	{
			// 		return;
			// 	}
			//
			// 	RabbitSenseComponent sense = pair.Value;
			//
			// 	uint nearestLion = GetNearestEntity(position, lionEntities, EntityType.Lion);
			// 	uint nearestDeadTree = GetNearestEntity(position, deadTreeEntities, EntityType.DeadTree);
			//
			// 	sense.NearestLionDistanceNormalized = GetNormalizedDistance(position, nearestLion);
			// 	sense.NearestDeadTreeDistanceNormalized = GetNormalizedDistance(position, nearestDeadTree);
			//
			// 	GetDirection(position, nearestLion, out sense.DirectionX, out sense.DirectionY);
			// });
		}

		private uint GetNearestEntity(PositionComponent<CoordinateType> selfPosition, List<uint> entities, EntityType entityType)
		{
			float nearestDistance = float.MaxValue;
			uint nearestEntity = 0;

			foreach (uint entity in entities)
			{
				
			}
			
			 // for (int i = 0; i < entities; i++)
			 // {
			 // 	uint entity = entities[i];
			 //
			 // 	if (!IsValidTarget(entity, entityType))
			 // 	{
			 // 		continue;
			 // 	}
			 //
			 // 	if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> position))
			 // 	{
			 // 		continue;
			 // 	}
			 //
			 // 	float dx = selfPosition.Position.X - position.Position.X;
			 // 	float dy = selfPosition.Position.Y - position.Position.Y;
			 //
			 // 	float distance = dx * dx + dy * dy;
			 //
			 // 	if (distance < nearestDistance)
			 // 	{
			 // 		nearestDistance = distance;
			 // 		nearestEntity = entity;
			 // 	}
			 // }

			return nearestEntity;
		}

		private bool IsValidTarget(uint entity, EntityType entityType)
		{
			if (entityType != EntityType.Lion)
			{
				return true;
			}

			if (!fitnessComponents.TryGetValue(entity, out FitnessComponent fitness))
			{
				return false;
			}

			return fitness.Alive;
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

			CoordinateType direction = targetPosition.Position.Subtract(selfPosition.Position).Normalize();

			x = direction.X;
			y = direction.Y;
		}

		public override void PostExecute(float deltaTime)
		{
			positionComponents = null;
			rabbitSenseComponents = null;
			fitnessComponents = null;

			lionEntities = null;
			deadTreeEntities = null;
		}

		public override void Dispose()
		{
			positionComponents = null;
			rabbitSenseComponents = null;
			fitnessComponents = null;

			lionEntities = null;
			deadTreeEntities = null;
		}
	}
}