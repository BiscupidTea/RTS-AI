using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class RabbitInputSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralInputComponent> inputComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			brainComponents = EcsManager.GetComponents<BrainComponent>();
			inputComponents = EcsManager.GetComponents<NeuralInputComponent>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(brainComponents, pair =>
			{
				uint brainEntity = pair.Key;
				BrainComponent brain = pair.Value;

				uint owner = brain.OwnerEntity;

				if (!inputComponents.TryGetValue(brainEntity, out NeuralInputComponent input))
				{
					return;
				}

				if (brain.Type == BrainType.FSM)
				{
					FillFSM(owner, input);
				}
				else if (brain.Type == BrainType.Escape)
				{
					FillEscape(owner, input);
				}
			});
		}

		private void FillFSM(uint ownerEntity, NeuralInputComponent input)
		{
			float nearestLionThreat = GetNearestLionThreat(ownerEntity);
			float nearestFoodValue = GetNearestFoodValue(ownerEntity);

			input.Values[0] = nearestLionThreat;
			input.Values[1] = nearestFoodValue;
		}

		private void FillEscape(uint ownerEntity, NeuralInputComponent input)
		{
			GetNearestLionData(ownerEntity, out float directionX, out float directionY, out float threat);

			input.Values[0] = directionX;
			input.Values[1] = directionY;
			input.Values[2] = threat;
		}

		private void GetNearestLionData(uint rabbitEntity, out float directionX, out float directionY, out float threat)
		{
			directionX = 0f;
			directionY = 0f;
			threat = 0f;

			if (!positionComponents.TryGetValue(rabbitEntity, out PositionComponent<CoordinateType> rabbitPosition))
			{
				return;
			}

			float nearestDistance = float.MaxValue;
			CoordinateType nearestLionPosition = default;

			foreach (KeyValuePair<uint, EntityTypeComponent> pair in entityTypeComponents)
			{
				if (pair.Value.EntityType != EntityType.Lion)
				{
					continue;
				}

				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> lionPosition))
				{
					continue;
				}

				float distance = rabbitPosition.Position.DistanceTo(lionPosition.Position);

				if (distance < nearestDistance)
				{
					nearestDistance = distance;
					nearestLionPosition = lionPosition.Position;
				}
			}

			if (nearestDistance == float.MaxValue)
			{
				return;
			}

			CoordinateType direction = nearestLionPosition.Subtract(rabbitPosition.Position);

			direction = direction.Normalize();

			directionX = direction.X;
			directionY = direction.Y;

			const float maxDistance = 50f;

			threat = 1f - MathF.Min(nearestDistance / maxDistance, 1f);
		}

		private float GetNearestLionThreat(uint rabbitEntity)
		{
			if (!positionComponents.TryGetValue(rabbitEntity, out PositionComponent<CoordinateType> rabbitPosition))
			{
				return 1f;
			}

			float nearestDistance = float.MaxValue;

			foreach (KeyValuePair<uint, EntityTypeComponent> pair in entityTypeComponents)
			{
				if (pair.Value.EntityType != EntityType.Lion)
				{
					continue;
				}

				uint lionEntity = pair.Key;

				if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPosition))
				{
					continue;
				}

				float distance = rabbitPosition.Position.DistanceTo(lionPosition.Position);

				if (distance < nearestDistance)
				{
					nearestDistance = distance;
				}
			}

			if (nearestDistance == float.MaxValue)
			{
				return 1f;
			}

			const float maxDistance = 50f;
			float threat = 1f - MathF.Min(nearestDistance / maxDistance, 1f);
			return threat;
		}

		private float GetNearestFoodValue(uint rabbitEntity)
		{
			if (!positionComponents.TryGetValue(rabbitEntity, out PositionComponent<CoordinateType> rabbitPosition))
			{
				return 0f;
			}

			float nearestDistance = float.MaxValue;

			foreach (KeyValuePair<uint, EntityTypeComponent> pair in entityTypeComponents)
			{
				if (pair.Value.EntityType != EntityType.DeadTree)
				{
					continue;
				}

				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> foodPosition))
				{
					continue;
				}

				float distance = rabbitPosition.Position.DistanceTo(foodPosition.Position);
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

		public override void PostExecute(float deltaTime)
		{
			brainComponents = null;
			inputComponents = null;
			positionComponents = null;
			entityTypeComponents = null;
		}

		public override void Dispose() { }
	}
}