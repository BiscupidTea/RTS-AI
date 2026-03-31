using System.Numerics;
using CitosIALib.FSM;

namespace CitosIALib.Agents;

public class EatHerbivoreState : EatState
{
	public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
	{
		brain = parameters[0] as Brains.Brain;
		return default;
	}

	public override BehavioursActions GetTickBehaviour(params object[] parameters)
	{
		BehavioursActions behaviour = new BehavioursActions();

		float[] outputs = parameters[0] as float[];
		position = (Vector2)parameters[1];
		Vector2 nearFoodPos = (Vector2)parameters[2];
		bool hasEatenEnoughFood = (bool)parameters[3];
		int counterEating = (int)parameters[4];
		int maxEating = (int)parameters[5];
		var onHasEatenEnoughFood = parameters[6] as Action<bool>;
		var onEaten = parameters[7] as Action<int>;
		AgentPlant plant = parameters[8] as AgentPlant;

		behaviour.AddMultitreadableBehaviours(0, () =>
		{
			if (plant == null)
			{
				return;
			}

			if (outputs[0] >= 0f)
			{
				if (position == nearFoodPos && !hasEatenEnoughFood)
				{
					if (plant.CanBeEaten())
					{
						plant.Eat();
						onEaten(++counterEating);
						brain.FitnessReward += 20;
						if (counterEating == maxEating)
						{
							brain.FitnessReward += 30;
							onHasEatenEnoughFood.Invoke(true);
						}
					}
				}
				else if (hasEatenEnoughFood || position != nearFoodPos)
				{
					brain.FitnessMultiplier -= 0.05f;
				}
			}
			else
			{
				if (position == nearFoodPos && !hasEatenEnoughFood)
				{
					brain.FitnessMultiplier -= 0.05f;
				}
				else if (hasEatenEnoughFood)
				{
					brain.FitnessMultiplier += 0.10f;
				}
			}
		});
		return behaviour;
	}

	public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
	{
		brain.ApplyFitness();
		return default;
	}
}