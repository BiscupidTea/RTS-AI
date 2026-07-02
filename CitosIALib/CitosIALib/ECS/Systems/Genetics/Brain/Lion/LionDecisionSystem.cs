using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Map;

namespace CitosIALib.ECS.Systems
{
	public sealed class LionDecisionSystem : ECSSystem
	{
		private const float ATTACK_DISTANCE = 1f;
		private const int FOOD_RABBIT = 10;

		private ConcurrentDictionary<uint, EntityThinkingComponent> entityThinkingComponents;
		private ConcurrentDictionary<uint, EntityTypeComponent> entityTypesComponents;

		private ConcurrentDictionary<uint, BrainComponent> brainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;

		private ConcurrentDictionary<uint, AnimalBehaviourComponent> behaviourComponents;
		private ConcurrentDictionary<uint, LionSenseComponent> lionSenseComponents;

		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;

		public override void Initialize() { }

		public override void PreExecute(float deltaTime)
		{
			entityThinkingComponents = EcsManager.GetComponents<EntityThinkingComponent>();
			entityTypesComponents = EcsManager.GetComponents<EntityTypeComponent>();

			brainComponents = EcsManager.GetComponents<BrainComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();

			behaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();
			lionSenseComponents = EcsManager.GetComponents<LionSenseComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();

			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(entityThinkingComponents, pair =>
			{
				uint entity = pair.Key;

				if (entityTypesComponents[entity].EntityType != EntityType.Lion)
				{
					return;
				}

				if (fsmComponents[entity].currentBehaviour != Behaviours.Idle ||
				    fsmComponents[entity].transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				AnimalBehaviourComponent CurrentBehaviour() => behaviourComponents[entity];

				switch (CurrentBehaviour().Behaviour)
				{
					case AnimalBehaviourType.HuntRabbit:
						ProcessRabbit(entity);
						break;

					case AnimalBehaviourType.HuntCaravan:
						ProcessCaravan(entity);
						break;

					default:
						MakeDecision(entity);
						break;
				}
			});
		}

		private void ProcessRabbit(uint entity)
		{
			AnimalBehaviourComponent CurrentBehaviour() => behaviourComponents[entity];
			FSMComponent CurrentFsm() => fsmComponents[entity];
			MovementComponent<CoordinateType> MovementComponent() => movementComponents[entity];
			LionSenseComponent LionSenseComponent() => lionSenseComponents[entity];

			if (LionSenseComponent().NearestRabbitEntity == 0)
			{
				CurrentBehaviour().Behaviour = AnimalBehaviourType.None;
				MovementComponent().TargetId = 0;
				return;
			}

			MovementComponent().TargetId = LionSenseComponent().NearestRabbitEntity;

			if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> lionPosition))
			{
				return;
			}

			if (!positionComponents.TryGetValue(LionSenseComponent().NearestRabbitEntity, out PositionComponent<CoordinateType> rabbitPosition))
			{
				CurrentBehaviour().Behaviour = AnimalBehaviourType.None;
				MovementComponent().TargetId = 0;
				return;
			}

			float distance = lionPosition.Position.DistanceTo(rabbitPosition.Position);

			if (distance > ATTACK_DISTANCE)
			{
				CurrentFsm().transitionTransitionsFlag = TransitionsFlags.ToPathing;
				return;
			}

			if (!fitnessComponents.TryGetValue(LionSenseComponent().NearestRabbitEntity, out FitnessComponent rabbitFitness))
			{
				return;
			}

			if (!fitnessComponents.TryGetValue(entity, out FitnessComponent lionFitness))
			{
				return;
			}

			rabbitFitness.Alive = false;
			lionFitness.Value += FOOD_RABBIT;

			CurrentBehaviour().Behaviour = AnimalBehaviourType.None;
			MovementComponent().TargetId = 0;
		}

		private void ProcessCaravan(uint entity)
		{
			AnimalBehaviourComponent CurrentBehaviour() => behaviourComponents[entity];
			FSMComponent CurrentFsm() => fsmComponents[entity];
			MovementComponent<CoordinateType> MovementComponent() => movementComponents[entity];
			LionSenseComponent LionSenseComponent() => lionSenseComponents[entity];

			if (LionSenseComponent().NearestCaravanEntity == 0)
			{
				CurrentBehaviour().Behaviour = AnimalBehaviourType.None;
				MovementComponent().TargetId = 0;
				return;
			}

			MovementComponent().TargetId = LionSenseComponent().NearestCaravanEntity;

			if (!positionComponents.TryGetValue(entity, out PositionComponent<CoordinateType> lionPosition))
			{
				return;
			}

			if (!positionComponents.TryGetValue(LionSenseComponent().NearestCaravanEntity, out PositionComponent<CoordinateType> caravanPosition))
			{
				CurrentBehaviour().Behaviour = AnimalBehaviourType.None;
				MovementComponent().TargetId = 0;
				return;
			}

			float distance = lionPosition.Position.DistanceTo(caravanPosition.Position);

			if (distance > ATTACK_DISTANCE)
			{
				CurrentFsm().transitionTransitionsFlag = TransitionsFlags.ToPathing;
				return;
			}

			if (!inventoryComponents.TryGetValue(LionSenseComponent().NearestCaravanEntity, out InventoryComponent inventory))
			{
				return;
			}

			if (!fitnessComponents.TryGetValue(entity, out FitnessComponent lionFitness))
			{
				return;
			}

			lionFitness.Value += inventory.Food;
			inventory.Food = 0;

			CurrentBehaviour().Behaviour = AnimalBehaviourType.None;
			MovementComponent().TargetId = 0;
		}

		private void MakeDecision(uint entity)
		{
			AnimalBehaviourComponent CurrentBehaviour() => behaviourComponents[entity];
			FSMComponent CurrentFsm() => fsmComponents[entity];
			MovementComponent<CoordinateType> MovementComponent() => movementComponents[entity];
			LionSenseComponent LionSenseComponent() => lionSenseComponents[entity];
			BrainComponent BrainComponent() => brainComponents[entityThinkingComponents[entity].Brains[(int)BrainType.FSM]];
			NeuralOutputComponent NeuralOutput() => outputComponents[BrainComponent().EntityOwnerID];

			if (NeuralOutput().Values[0] < 0.5f)
			{
				if (LionSenseComponent().NearestRabbitEntity == 0)
				{
					return;
				}

				CurrentBehaviour().Behaviour = AnimalBehaviourType.HuntRabbit;
				MovementComponent().TargetId = LionSenseComponent().NearestRabbitEntity;
			}
			else
			{
				if (LionSenseComponent().NearestCaravanEntity == 0)
				{
					return;
				}

				CurrentBehaviour().Behaviour = AnimalBehaviourType.HuntCaravan;
				MovementComponent().TargetId = LionSenseComponent().NearestCaravanEntity;
			}

			CurrentFsm().transitionTransitionsFlag = TransitionsFlags.ToPathing;
		}

		public override void PostExecute(float deltaTime)
		{
			NullComponents();
		}

		private void NullComponents()
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;

			brainComponents = null;
			outputComponents = null;

			behaviourComponents = null;
			lionSenseComponents = null;

			movementComponents = null;
			positionComponents = null;

			fitnessComponents = null;
			inventoryComponents = null;

			fsmComponents = null;
		}

		public override void Dispose()
		{
			NullComponents();
		}
	}
}