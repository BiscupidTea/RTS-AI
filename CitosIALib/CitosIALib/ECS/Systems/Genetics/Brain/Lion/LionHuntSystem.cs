using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class LionHuntSystem : ECSSystem
	{
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypesComponents;
		private ConcurrentDictionary<uint, AnimalBehaviourComponent> behaviourComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityTypesComponents = EcsManager.GetComponents<EntityTypeComponent>();

			behaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(behaviourComponents, pair =>
			{
				uint lionEntity = pair.Key;
				AnimalBehaviourComponent behaviour = pair.Value;

				if (entityTypesComponents.TryGetValue(lionEntity, out EntityTypeComponent typeComponent))
				{
					if (typeComponent.EntityType != EntityType.Lion)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (!fsmComponents.TryGetValue(lionEntity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Hunt)
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (behaviour.Behaviour == AnimalBehaviourType.HuntRabbit)
				{
					SetNearestTarget(lionEntity, EntityType.Rabbit, fsm);
				}
				else if (behaviour.Behaviour == AnimalBehaviourType.HuntCaravan)
				{
					SetNearestTarget(lionEntity, EntityType.Caravan, fsm);
				}
			});
		}

		private void SetNearestTarget(uint lionEntity, EntityType targetType, FSMComponent fsm)
		{
			if (!movementComponents.TryGetValue(lionEntity, out MovementComponent<CoordinateType> movement))
			{
				return;
			}

			uint targetEntity = FindNearestTarget(lionEntity, targetType);

			if (targetEntity == 0)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
				return;
			}

			movement.TargetId = targetEntity;
			fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
		}

		private uint FindNearestTarget(uint lionEntity, EntityType searchEntity)
		{
			if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPosition))
			{
				return 0;
			}

			List<uint> entities = EcsManager.GetEntitiesByType(searchEntity);

			uint nearestEntity = 0;
			float nearestDistance = float.MaxValue;

			foreach (uint entity in entities)
			{
				if (!IsValidTarget(entity, searchEntity))
				{
					continue;
				}

				if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> targetPosition))
				{
					continue;
				}

				float distance = lionPosition.Position.DistanceTo(targetPosition.Position);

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
					if (!fitnessComponents.TryGetValue(entity, out FitnessComponent fitness))
					{
						return false;
					}

					return fitness.Alive;

				case EntityType.Caravan:
					if (!inventoryComponents.TryGetValue(entity, out InventoryComponent inventory))
					{
						return false;
					}

					return inventory.Food > 0;
			}

			return false;
		}

		public override void PostExecute(float deltaTime)
		{
			entityTypesComponents = null;
			behaviourComponents = null;
			movementComponents = null;
			fitnessComponents = null;
			inventoryComponents = null;
			positionComponents = null;
			fsmComponents = null;
		}

		public override void Dispose() { }
	}
}