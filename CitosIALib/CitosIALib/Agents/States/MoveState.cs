using System.Numerics;
using CitosIALib.Brains;
using CitosIALib.FSM;

namespace CitosIALib.Agents
{
	public abstract class MoveState : State
	{
		protected Vector2 position;
		protected Brain brain;
		protected float positiveHalf;
		protected float negativeHalf;

		protected Vector2 GetDir(float x)
		{
			Vector2 dir = new Vector2();
			if (x > positiveHalf)
			{
				dir = new Vector2(1, 0);
			}
			else if (x < positiveHalf && x > 0)
			{
				dir = new Vector2(-1, 0);
			}
			else if (x < 0 && x < negativeHalf)
			{
				dir = new Vector2(0, 1);
			}
			else if (x < negativeHalf)
			{
				dir = new Vector2(0, -1);
			}

			return dir;
		}

		protected float GetDistanceFrom(List<Vector2> enemies)
		{
			float distance = float.MaxValue;
			foreach (var enemy in enemies)
			{
				float newDistance = Vector2.Distance(position, enemy);
				if (distance > newDistance)
				{
					distance = newDistance;
				}
			}

			return distance;
		}
	}
}