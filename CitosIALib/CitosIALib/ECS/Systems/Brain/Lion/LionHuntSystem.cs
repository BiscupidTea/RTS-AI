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
		private ConcurrentDictionary<uint, AnimalBehaviourComponent> animalBehaviourComponents;

		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;

		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			animalBehaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();

			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();
			entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();

			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(animalBehaviourComponents, pair =>
			{
				uint lionEntity = pair.Key;
				AnimalBehaviourComponent behaviour = pair.Value;

				if (!fsmComponents.TryGetValue(lionEntity, out FSMComponent fsm))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Hunt)
				{
					return;
				}

				if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPosition))
				{
					return;
				}

				uint targetEntity = FindClosestTarget(lionPosition, behaviour.Behaviour);

				if (targetEntity == 0)
				{
					fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
					return;
				}

				if (movementComponents.TryGetValue(lionEntity, out MovementComponent<CoordinateType> movement))
				{
					movement.TargetId = targetEntity;
				}

				fsm.transitionTransitionsFlag = TransitionsFlags.ToPathing;
			});
		}

		private uint FindClosestTarget(PositionComponent<CoordinateType> lionPosition, AnimalBehaviourType behaviour)
		{
			float nearestDistance = float.MaxValue;
			uint nearestEntity = 0;

			foreach (KeyValuePair<uint, EntityTypeComponent> pair in entityTypeComponents)
			{
				bool validTarget = false;

				switch (behaviour)
				{
					case AnimalBehaviourType.HuntRabbit:
					{
						if (pair.Value.EntityType != EntityType.Rabbit)
						{
							continue;
						}

						if (!fitnessComponents.TryGetValue(pair.Key, out FitnessComponent fitness))
						{
							continue;
						}

						validTarget = fitness.Alive;

						break;
					}

					case AnimalBehaviourType.HuntCaravan:
					{
						if (pair.Value.EntityType != EntityType.Caravan)
						{
							continue;
						}

						if (!inventoryComponents.TryGetValue(pair.Key, out InventoryComponent inventory))
						{
							continue;
						}

						validTarget = inventory.Food > 0;

						break;
					}
				}

				if (!validTarget)
				{
					continue;
				}

				if (!positionComponents.TryGetValue(pair.Key, out PositionComponent<CoordinateType> targetPosition))
				{
					continue;
				}

				float distance = lionPosition.Position.DistanceTo(targetPosition.Position);

				if (distance < nearestDistance)
				{
					nearestDistance = distance;
					nearestEntity = pair.Key;
				}
			}

			return nearestEntity;
		}

		public override void PostExecute(float deltaTime)
		{
			animalBehaviourComponents = null;

			positionComponents = null;
			entityTypeComponents = null;
			inventoryComponents = null;

			fitnessComponents = null;
			movementComponents = null;

			fsmComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}