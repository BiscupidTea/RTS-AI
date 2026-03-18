using System.Numerics;

namespace CitosIALib.Agents
{
	public class AgentCarnivore : Agent
	{
		public Brain.Brain moveToFoodBrain = new Brain.Brain();
		public Brain.Brain eatBrain = new Brain.Brain();
		int counterEating = 0;
		Vector2 nearestFoodPosition;
		AgentHerbivore herbivore;

		public AgentCarnivore(Simulation simulation, GridManager gridManager,
			Brain.Brain mainBrain, Brain.Brain moveToFoodBrain, Brain.Brain eatBrain) : base(simulation, gridManager, mainBrain)
		{
			Action<bool> onHasEantenEnoughFood;
			Action<Vector2> onMove;
			Action<int> onEaten;

			maxFood = 3;

			this.moveToFoodBrain = moveToFoodBrain;
			this.eatBrain = eatBrain;

			fsmController.AddBehaviour<MoveToEatCarnivoreState>(Behaviours.MoveToFood,
				onEnterParameters: () => { return new object[] { moveToFoodBrain }; },
				onTickParameters: () =>
				{
					return new object[]
					{
						moveToFoodBrain.outputs, position, nearestFoodPosition, onMove = MoveTo, herbivore
					};
				});

			fsmController.AddBehaviour<EatCarnivoreState>(Behaviours.Eat,
				onEnterParameters: () => { return new object[] { eatBrain }; },
				onTickParameters: () =>
				{
					return new object[]
					{
						eatBrain.outputs, position, nearestFoodPosition,
						hasEaten, counterEating, maxFood,
						onHasEantenEnoughFood = b =>
							hasEaten = b,
						onEaten = i => counterEating = i,
						herbivore
					};
				});

			fsmController.SetTransition(Behaviours.MoveToFood, Flags.OnTransitionEat, Behaviours.Eat);
			fsmController.SetTransition(Behaviours.Eat, Flags.OnTransitionMoveToEat, Behaviours.MoveToFood);

			fsmController.ForcedState(Behaviours.MoveToFood);
		}

		public override void Update(float deltaTime)
		{
			ChooseNextState(mainBrain.outputs);
			fsmController.Tick();
		}

		public override void Reset()
		{
			mainBrain.FitnessMultiplier = 1;
			mainBrain.FitnessReward = 0;

			moveToFoodBrain.FitnessMultiplier = 1;
			moveToFoodBrain.FitnessReward = 0;

			eatBrain.FitnessMultiplier = 1;
			eatBrain.FitnessReward = 0;

			currentFood = 0;
			hasEaten = false;
			position = gridManager.GetRandomValuePositionGrid();

			fsmController.ForcedState(Behaviours.MoveToFood);
		}

		public override void ChooseNextState(float[] outputs)
		{
			if (outputs[0] > 0.0f)
			{
				fsmController.Transition(Flags.OnTransitionMoveToEat);
			}
			else if (outputs[1] > 0.0f)
			{
				fsmController.Transition(Flags.OnTransitionEat);
			}
		}

		public override void MoveTo(Vector2 direction)
		{
			position = gridManager.GetNewPositionInGrid(position, direction);
		}

		public override void SettingBrainUpdate(float deltaTime)
		{
			nearestFoodPosition = GetNearestFoodPosition();
			herbivore = GetNearestFood();

			mainBrain.inputs = new[]
				{ position.X, position.Y, nearestFoodPosition.X, nearestFoodPosition.Y, hasEaten ? 1 : -1, };
			moveToFoodBrain.inputs = new[] { position.X, position.Y, nearestFoodPosition.X, nearestFoodPosition.Y };
			eatBrain.inputs = new[]
				{ position.X, position.Y, nearestFoodPosition.X, nearestFoodPosition.Y, hasEaten ? 1 : -1 };
		}

		private AgentHerbivore GetNearestFood()
		{
			return simulation.GetNearestHerbivoreAgent(position);
		}

		public override Vector2 GetNearestFoodPosition()
		{
			return simulation.GetNearestHerbivorePosition(position);
		}

		public override void SetEatState(bool state)
		{
			hasEaten = state;
		}

		public override void ApplyFitness()
		{
			moveToFoodBrain.ApplyFitness();
			eatBrain.ApplyFitness();

			mainBrain.FitnessMultiplier = 1.0f;
			mainBrain.FitnessReward = 0f;
			mainBrain.FitnessReward = eatBrain.FitnessReward + moveToFoodBrain.FitnessReward;
			mainBrain.FitnessMultiplier += eatBrain.FitnessMultiplier + moveToFoodBrain.FitnessMultiplier;

			mainBrain.ApplyFitness();
		}
	}
}