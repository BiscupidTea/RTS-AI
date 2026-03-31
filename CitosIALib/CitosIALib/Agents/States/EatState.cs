using System.Numerics;
using CitosIALib.Brains;
using CitosIALib.FSM;

namespace CitosIALib.Agents
{
	public abstract class EatState : State
	{
		protected Vector2 position;
		protected Brain brain;
	}
}