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
				EntityThinkingComponent entityThinkingComponent = pair.Value;

				uint brainEntity;
				if (brainComponents.TryGetValue(entityThinkingComponent.brains[(int)BrainType.FSM], out BrainComponent brainComponent))
				{
					if (brainComponent.Type != BrainType.FSM)
					{
						throw new ArgumentNullException();
					}

					brainEntity = brainComponent.EntityOwnerID;
				}
				else
				{
					return;
				}
				
				if (entityTypesComponents.TryGetValue(entity, out EntityTypeComponent entityType))
				{
					if (entityType.EntityType != EntityType.Lion)
					{
						return;
					}
				}
				else
				{
					return;
				}

				if (!fsmComponents.TryGetValue(entity, out FSMComponent fsm))
				{
					return;
				}

				if (!behaviourComponents.TryGetValue(entity, out AnimalBehaviourComponent behaviour))
				{
					return;
				}

				if (!fitnessComponents.TryGetValue(entity, out FitnessComponent fitness))
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Idle)
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				switch (behaviour.Behaviour)
				{
					case AnimalBehaviourType.HuntRabbit:
						ProcessRabbitHunt(entity, behaviour, fsm, fitness);
						break;

					case AnimalBehaviourType.HuntCaravan:
						ProcessCaravanHunt(entity, behaviour, fsm, fitness);
						break;

					default:
						MakeNewDecision(brainEntity, behaviour, fsm);
						break;
				}
			});
		}
		
		private void ProcessRabbitHunt(uint lionEntity, AnimalBehaviourComponent behaviour, FSMComponent fsm, FitnessComponent fitness)
		{
			if (!movementComponents.TryGetValue(lionEntity, out MovementComponent<CoordinateType> movement))
			{
				return;
			}

			uint rabbitEntity = movement.TargetId;

			if (!fitnessComponents.TryGetValue(rabbitEntity, out FitnessComponent rabbitFitness))
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
				return;
			}

			if (!rabbitFitness.Alive)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
				return;
			}

			if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPosition))
			{
				return;
			}

			if (!positionComponents.TryGetValue(rabbitEntity, out PositionComponent<CoordinateType> rabbitPosition))
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
				return;
			}

			float distance = lionPosition.Position.DistanceTo(rabbitPosition.Position);

			if (distance > ATTACK_DISTANCE)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
				return;
			}

			rabbitFitness.Alive = false;
			fitness.Value += FOOD_RABBIT;

			behaviour.Behaviour = AnimalBehaviourType.None;
			fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
			movement.TargetId = 0;
		}

		private void ProcessCaravanHunt(uint lionEntity, AnimalBehaviourComponent behaviour, FSMComponent fsm, FitnessComponent fitness)
		{
			if (!movementComponents.TryGetValue(lionEntity, out MovementComponent<CoordinateType> movement))
			{
				return;
			}

			uint caravanEntity = movement.TargetId;

			if (!inventoryComponents.TryGetValue(caravanEntity, out InventoryComponent inventory))
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
				return;
			}

			if (inventory.Food <= 0)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
				return;
			}

			if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPosition))
			{
				return;
			}

			if (!positionComponents.TryGetValue(caravanEntity, out PositionComponent<CoordinateType> caravanPosition))
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
				return;
			}

			float distance = lionPosition.Position.DistanceTo(caravanPosition.Position);

			if (distance > ATTACK_DISTANCE)
			{
				fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
				return;
			}

			fitness.Value += inventory.Food;
			inventory.Food = 0;

			behaviour.Behaviour = AnimalBehaviourType.None;
			fsm.transitionTransitionsFlag = TransitionsFlags.ToIdle;
			movement.TargetId = 0;
		}
		
		private void MakeNewDecision(uint brainEntity, AnimalBehaviourComponent behaviour, FSMComponent fsm)
		{
			if (!outputComponents.TryGetValue(brainEntity, out NeuralOutputComponent output))
			{
				return;
			}

			float decision = output.Values[0];

			behaviour.Behaviour = decision < 0.5f ? AnimalBehaviourType.HuntRabbit : AnimalBehaviourType.HuntCaravan;

			fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
		}

		public override void PostExecute(float deltaTime)
		{
			entityThinkingComponents = null;
			entityTypesComponents = null;
			
			brainComponents = null;
			outputComponents = null;
			behaviourComponents = null;

			movementComponents = null;
			positionComponents = null;

			fitnessComponents = null;
			inventoryComponents = null;

			fsmComponents = null;
		}

		public override void Dispose() { }
	}
}