using System.Numerics;
using CitosIALib.Brains;
using CitosIALib.FSM;

namespace CitosIALib.Agents;

public class MoveToEatCarnivoreState : MoveState
{
	private int movesPerTurn = 2;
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
		Action<Vector2> onMove = parameters[3] as Action<Vector2>;
		AgentHerbivore herbivore = parameters[4] as AgentHerbivore;

		behaviour.AddMultitreadableBehaviours(0, () =>
		{
			if (position == nearFoodPos)
			{
				herbivore.ReceiveDamage();
			}

			Vector2[] direction = new Vector2[movesPerTurn];
			for (int i = 0; i < direction.Length; i++)
			{
				direction[i] = GetDir(outputs[i]);
			}

			foreach (Vector2 direc in direction)
			{
				onMove?.Invoke(direc);
			}

			List<Vector2> newPositions = new List<Vector2> { nearFoodPos };
			float distanceFromFood = GetDistanceFrom(newPositions);
			if (distanceFromFood <= previousDistance)
			{
				brain.FitnessReward += 20;
				brain.FitnessMultiplier += 0.05f;
			}
			else
			{
				brain.FitnessMultiplier -= 0.05f;
			}

			previousDistance = distanceFromFood;
		});
		return behaviour;
	}

	public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
	{
		brain.ApplyFitness();
		return default;
	}
}