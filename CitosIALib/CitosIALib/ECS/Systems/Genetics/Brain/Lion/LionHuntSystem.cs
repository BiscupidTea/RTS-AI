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
		private const float ATTACK_DISTANCE = 1f;
		private const int FOOD_RABBIT = 10;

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

				if (!behaviourComponents.ContainsKey(entity))
				{
					continue;
				}

				if (!lionSenseComponents.ContainsKey(entity))
				{
					continue;
				}

				if (!movementComponents.ContainsKey(entity))
				{
					continue;
				}

				if (!positionComponents.ContainsKey(entity))
				{
					continue;
				}

				if (!fitnessComponents.ContainsKey(entity))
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

				if (Sense().NearestRabbitEntity == 0)
				{
					Behaviour().Behaviour = AnimalBehaviourType.None;
					Movement().TargetId = 0;
					return;
				}

				Movement().TargetId = Sense().NearestRabbitEntity;

				if (!positionComponents.TryGetValue(Sense().NearestRabbitEntity, out PositionComponent<CoordinateType> rabbitPosition))
				{
					Behaviour().Behaviour = AnimalBehaviourType.None;
					Movement().TargetId = 0;
					return;
				}

				float distance = LionPosition().Position.DistanceTo(rabbitPosition.Position);

				if (distance > ATTACK_DISTANCE)
				{
					Fsm().transitionTransitionsFlag = TransitionsFlags.ToPathing;
					return;
				}

				if (Behaviour().Behaviour == AnimalBehaviourType.HuntCaravan)
				{
					if (inventoryComponents.TryGetValue(Sense().NearestCaravanEntity, out InventoryComponent inventory))
					{
						LionFitness().Value += inventory.Food;
						inventory.Food = 0;
					}
				}
				else if (Behaviour().Behaviour == AnimalBehaviourType.HuntRabbit)
				{
					if (fitnessComponents.TryGetValue(Sense().NearestRabbitEntity, out FitnessComponent rabbitFitness))
					{
						rabbitFitness.Alive = false;
						LionFitness().Value += FOOD_RABBIT;
					}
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