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
		private const float FOOD_RABBIT = 10f;

		private ConcurrentDictionary<uint, LionBrainComponent> lionBrainComponents;
		private ConcurrentDictionary<uint, NeuralOutputComponent> outputComponents;
		private ConcurrentDictionary<uint, AnimalBehaviourComponent> animalBehaviourComponents;

		private ConcurrentDictionary<uint, MovementComponent<CoordinateType>> movementComponents;
		private ConcurrentDictionary<uint, PositionComponent<CoordinateType>> positionComponents;

		private ConcurrentDictionary<uint, FitnessComponent> fitnessComponents;
		private ConcurrentDictionary<uint, HungerComponent> hungerComponents;
		private ConcurrentDictionary<uint, InventoryComponent> inventoryComponents;

		public override void Initialize()
		{
		}

		public override void PreExecute(float deltaTime)
		{
			lionBrainComponents = EcsManager.GetComponents<LionBrainComponent>();
			outputComponents = EcsManager.GetComponents<NeuralOutputComponent>();
			animalBehaviourComponents = EcsManager.GetComponents<AnimalBehaviourComponent>();

			movementComponents = EcsManager.GetComponents<MovementComponent<CoordinateType>>();
			positionComponents = EcsManager.GetComponents<PositionComponent<CoordinateType>>();

			fitnessComponents = EcsManager.GetComponents<FitnessComponent>();
			hungerComponents = EcsManager.GetComponents<HungerComponent>();
			inventoryComponents = EcsManager.GetComponents<InventoryComponent>();

			fsmComponents = EcsManager.GetComponents<FSMComponent>();
		}

		public override void Execute(float deltaTime)
		{
			Parallel.ForEach(lionBrainComponents, pair =>
			{
				uint lionEntity = pair.Key;
				LionBrainComponent lionBrain = pair.Value;

				if (!fsmComponents.TryGetValue(lionEntity, out FSMComponent fsm))
				{
					return;
				}

				if (!animalBehaviourComponents.TryGetValue(lionEntity, out AnimalBehaviourComponent behaviour))
				{
					return;
				}

				if (fsm.transitionTransitionsFlag != TransitionsFlags.None)
				{
					return;
				}

				if (fsm.currentBehaviour != Behaviours.Idle)
				{
					return;
				}

				switch (behaviour.Behaviour)
				{
					case AnimalBehaviourType.HuntRabbit:
						ProcessRabbitHunt(lionEntity, behaviour, fsm);
						return;

					case AnimalBehaviourType.HuntCaravan:
						ProcessCaravanHunt(lionEntity, behaviour, fsm);
						return;
				}

				if (!outputComponents.TryGetValue(lionBrain.FSMBrain, out NeuralOutputComponent outputs))
				{
					return;
				}

				if (outputs.Values == null || outputs.Values.Length != 2)
				{
					return;
				}

				int bestIndex = 0;
				float bestValue = outputs.Values[0];

				for (int i = 1; i < outputs.Values.Length; i++)
				{
					if (outputs.Values[i] > bestValue)
					{
						bestValue = outputs.Values[i];
						bestIndex = i;
					}
				}

				switch (bestIndex)
				{
					case 0:
						behaviour.Behaviour = AnimalBehaviourType.HuntRabbit;
						break;

					case 1:
						behaviour.Behaviour = AnimalBehaviourType.HuntCaravan;
						break;
				}

				fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
			});
		}

		private void ProcessRabbitHunt(uint lionEntity, AnimalBehaviourComponent behaviour, FSMComponent fsm)
		{
			if (!movementComponents.TryGetValue(lionEntity, out MovementComponent<CoordinateType> movement))
			{
				behaviour.Behaviour = AnimalBehaviourType.None;
				return;
			}

			if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPosition))
			{
				return;
			}

			if (!positionComponents.TryGetValue(movement.TargetId, out PositionComponent<CoordinateType> rabbitPosition))
			{
				behaviour.Behaviour = AnimalBehaviourType.None;
				return;
			}

			if (!fitnessComponents.TryGetValue(movement.TargetId, out FitnessComponent rabbitFitness))
			{
				behaviour.Behaviour = AnimalBehaviourType.None;
				return;
			}

			if (!rabbitFitness.Alive)
			{
				behaviour.Behaviour = AnimalBehaviourType.None;
				return;
			}

			float distance = lionPosition.Position.DistanceTo(rabbitPosition.Position);

			if (distance <= ATTACK_DISTANCE)
			{
				rabbitFitness.Alive = false;

				if (hungerComponents.TryGetValue(lionEntity, out HungerComponent hunger))
				{
					hunger.TotalFoodConsumed += FOOD_RABBIT;
				}

				behaviour.Behaviour = AnimalBehaviourType.None;
				return;
			}

			fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
		}

		private void ProcessCaravanHunt(uint lionEntity, AnimalBehaviourComponent behaviour, FSMComponent fsm)
		{
			if (!movementComponents.TryGetValue(lionEntity, out MovementComponent<CoordinateType> movement))
			{
				behaviour.Behaviour = AnimalBehaviourType.None;
				return;
			}

			if (!positionComponents.TryGetValue(lionEntity, out PositionComponent<CoordinateType> lionPosition))
			{
				return;
			}

			if (!positionComponents.TryGetValue(movement.TargetId, out PositionComponent<CoordinateType> caravanPosition))
			{
				behaviour.Behaviour = AnimalBehaviourType.None;
				return;
			}

			if (!inventoryComponents.TryGetValue(movement.TargetId, out InventoryComponent inventory))
			{
				behaviour.Behaviour = AnimalBehaviourType.None;
				return;
			}

			float distance = lionPosition.Position.DistanceTo(caravanPosition.Position);

			if (distance <= ATTACK_DISTANCE)
			{
				if (hungerComponents.TryGetValue(lionEntity, out HungerComponent hunger))
				{
					hunger.TotalFoodConsumed += inventory.Food;
				}

				inventory.Food = 0;

				behaviour.Behaviour = AnimalBehaviourType.None;
				return;
			}

			fsm.transitionTransitionsFlag = TransitionsFlags.ToHunt;
		}

		public override void PostExecute(float deltaTime)
		{
			lionBrainComponents = null;
			outputComponents = null;
			animalBehaviourComponents = null;

			movementComponents = null;
			positionComponents = null;

			fitnessComponents = null;
			hungerComponents = null;
			inventoryComponents = null;

			fsmComponents = null;
		}

		public override void Dispose()
		{
		}
	}
}