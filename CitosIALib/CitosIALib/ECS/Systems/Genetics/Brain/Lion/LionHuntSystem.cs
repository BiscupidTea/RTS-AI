using System;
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
		private const float ATTACK_DISTANCE = 0.1f;
		private const int FOOD_RABBIT = 10;
		
		private const float CHASE_REWARD = 0.1f;

		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypesComponents;

		private ConcurrentDictionary<uint, AnimalBehaviourComponent> behaviourComponents;
		private ConcurrentDictionary<uint, LionSenseComponent> lionSenseComponents;

		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;

		private ConcurrentBag<uint> entityExecute;

		public override void Initialize()
		{
			entityExecute = new ConcurrentBag<uint>();
		}

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			entityTypesComponents = EcsManager.GetComponents<EntityTypeComponent>();

			behaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			lionSenseComponents = EcsManager.GetComponents<LionSenseComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();

			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();

			foreach (KeyValuePair<uint, EntityThinkingComponent> pair in entityThinkingComponents)
			{
				uint entity = pair.Key;

				if (!entityTypesComponents.TryGetValue(entity, out EntityTypeComponent type) ||
				    type.EntityType != EntityType.Lion)
				{
					continue;
				}

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm) ||
				    fsm.currentBehaviour != Behaviours.Idle ||
				    fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					continue;
				}

				entityExecute.Add(entity);
			}
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityExecute, pair =>
			{
				uint Entity() => pair;

				AnimalBehaviourComponent Behaviour() => behaviourComponents[Entity()];
				FSMComponent Fsm() => fsmComponents[Entity()];
				MovementComponent<CoordinateType> Movement() => movementComponents[Entity()];
				LionSenseComponent Sense() => lionSenseComponents[Entity()];
				PositionComponent<CoordinateType> LionPosition() => positionComponents[Entity()];
				FitnessComponent LionFitness() => fitnessComponents[Entity()];

				uint targetEntity;

				switch (Behaviour().Behaviour)
				{
					case AnimalBehaviourType.HuntRabbit:
						targetEntity = Sense().NearestRabbitEntity;
						break;

					case AnimalBehaviourType.HuntCaravan:
						targetEntity = Sense().NearestCaravanEntity;
						break;

					default:
						Behaviour().Behaviour = AnimalBehaviourType.None;
						Movement().TargetId = 0;
						return;
				}

				if (targetEntity == 0)
				{
					Behaviour().Behaviour = AnimalBehaviourType.None;
					Movement().TargetId = 0;
					return;
				}

				Movement().TargetId = targetEntity;

				if (!positionComponents.TryGetValue(targetEntity, out PositionComponent<CoordinateType> targetPosition))
				{
					Behaviour().Behaviour = AnimalBehaviourType.None;
					Movement().TargetId = 0;
					return;
				}

				float distance = LionPosition().Position.DistanceTo(targetPosition.Position);

				switch (Behaviour().Behaviour)
				{
					case AnimalBehaviourType.HuntRabbit:
						LionFitness().Value += Sense().NearestRabbit * 0.01f;
						break;

					case AnimalBehaviourType.HuntCaravan:
						LionFitness().Value += Sense().NearestCaravan * 0.01f;
						break;
				}

				if (distance > ATTACK_DISTANCE)
				{
					float closeness = 1f - MathF.Min(distance / 50f, 1f);

					LionFitness().Value += closeness * CHASE_REWARD * deltaTime;

					Fsm().transitionTransitionsFlag = TransitionsFlags.ToPathing;
					return;
				}

				switch (Behaviour().Behaviour)
				{
					case AnimalBehaviourType.HuntRabbit:
						LionFitness().Value += FOOD_RABBIT;
						EcsManager.AddComponent(targetEntity, new DestroyComponent());
						break;

					case AnimalBehaviourType.HuntCaravan:

						InventoryComponent inventory = inventoryComponents[targetEntity];

						LionFitness().Value += inventory.Food;
						inventory.Food = 0;

						if (!EcsManager.HasComponent<AlarmTriggerComponent>(targetEntity))
						{
							EcsManager.AddComponent(targetEntity, new AlarmTriggerComponent());
						}

						break;
				}

				Behaviour().Behaviour = AnimalBehaviourType.None;
				Movement().TargetId = 0;
			});
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;

			behaviourComponents = null;
			lionSenseComponents = null;

			movementComponents = null;
			positionComponents = null;

			fitnessComponents = null;
			inventoryComponents = null;

			fsmComponents = null;

			entityExecute.Clear();
		}

		public override void Dispose()
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;

			behaviourComponents = null;
			lionSenseComponents = null;

			movementComponents = null;
			positionComponents = null;

			fitnessComponents = null;
			inventoryComponents = null;

			fsmComponents = null;

			entityExecute = null;
		}
	}
}