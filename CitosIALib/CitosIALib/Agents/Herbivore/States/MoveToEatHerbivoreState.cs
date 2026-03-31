using System.Numerics;
using CitosIALib.Brains;
using CitosIALib.FSM;

namespace CitosIALib.Agents;

public class MoveToEatHerbivoreState : MoveState
{
	List<Vector2> nearEnemyPositions = new List<Vector2>();
	private float previousDistance;

	public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
	{
		brain = parameters[0] as Brains.Brain;
		positiveHalf = Neuron.Sigmoid(0.5f, brain.p);
		negativeHalf = Neuron.Sigmoid(-0.5f, brain.p);
		return default;
	}

	public override BehavioursActions GetTickBehaviour(params object[] parameters)
	{
		BehavioursActions behaviour = new BehavioursActions();

		float[] outputs = parameters[0] as float[];
		position = (Vector2)parameters[1];
		Vector2 nearFoodPos = (Vector2)parameters[2];
		var onMove = parameters[3] as Action<Vector2>;
		AgentPlant plant = parameters[4] as AgentPlant;

		behaviour.AddMultitreadableBehaviours(0, () =>
		{
			positiveHalf = Neuron.Sigmoid(0.5f, brain.p);
			negativeHalf = Neuron.Sigmoid(-0.5f, brain.p);

			int movementPerTurn = 0;

			if (outputs[0] > positiveHalf)
			{
				movementPerTurn = 3;
			}
			else if (outputs[0] < positiveHalf && outputs[0] > 0)
			{
				movementPerTurn = 2;
			}
			else if (outputs[0] < 0 && outputs[0] > negativeHalf)
			{
				movementPerTurn = 1;
			}
			else if (outputs[0] < negativeHalf)
			{
				movementPerTurn = 0;
			}

			Vector2[] direction = new Vector2[movementPerTurn];
			for (int i = 0; i < movementPerTurn; i++)
			{
				direction[i] = GetDir(outputs[i + 1]);
			}

			if (movementPerTurn > 0)
			{
				foreach (Vector2 direc in direction)
				{
					onMove.Invoke(direc);
				}

				List<Vector2> newPositions = new List<Vector2>();
				newPositions.Add(nearFoodPos);

				float distanceFromFood = GetDistanceFrom(newPositions);
				if (distanceFromFood <= previousDistance)
				{
					brain.FitnessReward += 20;
					brain.FitnessMultiplier += 0.10f;
				}
				else
				{
					brain.FitnessMultiplier -= 0.05f;
				}

				previousDistance = distanceFromFood;
			}
		});
		return behaviour;
	}

	public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
	{
		return default;
	}
}