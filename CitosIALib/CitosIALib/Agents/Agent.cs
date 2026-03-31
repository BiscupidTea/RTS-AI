using System.Numerics;
using CitosIALib.Brains;
using CitosIALib.FSM;
using CitosIALib.Map;

namespace CitosIALib.Agents
{
	[Serializable]
	public abstract class Agent : Entity<CoordinateType>
	{
		public Brain mainBrain;
		protected FSM<Behaviours, Flags> fsmController;

		protected Agent(Brain mainBrain, CoordinateType startPosition) : base(startPosition)
		{
			fsmController = new FSM<Behaviours, Flags>();
			this.mainBrain = mainBrain;
		}

		public abstract void Reset();
		public abstract void Update(float deltaTime);
		public abstract void ChooseNextState(float[] outputs);
		public abstract void MoveTo(Vector2 direction);
		public abstract Vector2 GetNearestFoodPosition();
		public abstract void SettingBrainUpdate(float deltaTime);
		public abstract void ApplyFitness();

		public float[] GetMainBrainGenome()
		{
			return mainBrain.outputs;
		}
	}
}