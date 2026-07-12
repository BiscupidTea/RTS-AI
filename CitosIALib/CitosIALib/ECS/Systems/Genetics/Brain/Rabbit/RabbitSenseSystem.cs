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

		private IEnumerable<uint> lionEntities;
		private IEnumerable<uint> deadTreeEntities;

		public override void Initialize()
		{
			lionEntities = Array.Empty<uint>();
			deadTreeEntities = Array.Empty<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			rabbitSenseComponents = EcsManager.GetComponents<RabbitSenseComponent>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();

			lionEntities = EcsManager.GetEntitiesWithComponents(typeof(LionSenseComponent));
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

				uint nearestLion = GetNearestEntity(position, lionEntities, out float lionDistance);
				uint nearestDeadTree = GetNearestEntity(position, deadTreeEntities, out float treeDistance);

				sense.NearestLionDistanceNormalized = NormalizeDistance(lionDistance);
				sense.NearestDeadTreeDistanceNormalized = NormalizeDistance(treeDistance);

				GetDirection(position, nearestLion, out sense.DirectionX, out sense.DirectionY);
			});
		}

		private uint GetNearestEntity(PositionComponent<CoordinateType> selfPosition, IEnumerable<uint> entities, out float nearestDistance)
		{
			float nearestDistanceSquared = MaxSenseDistance * MaxSenseDistance;
			uint nearestEntity = 0;

			foreach (uint entity in entities)
			{
				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> targetPosition))
				{
					continue;
				}

				float dx = selfPosition.Position.X - targetPosition.Position.X;
				float dy = selfPosition.Position.Y - targetPosition.Position.Y;

				float distanceSquared = dx * dx + dy * dy;

				if (distanceSquared < nearestDistanceSquared)
				{
					nearestDistanceSquared = distanceSquared;
					nearestEntity = entity;
				}
			}

			nearestDistance = MathF.Sqrt(nearestDistanceSquared);

			return nearestEntity;
		}


		private float NormalizeDistance(float distance)
		{
			if (distance >= MaxSenseDistance)
			{
				return 0f;
			}

			return 1f - (distance / MaxSenseDistance);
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