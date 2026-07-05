using CitosIALib.ECS;

namespace CitosIALib.Tools
{
	public sealed class SimulationSettingsComponent : ECSComponent
	{
		public int MapWidth;
		public int MapHeight;
		public float NodeGap;

		public int TreeCount;
		public int TreeResources;

		public int GoldMineCount;
		public int GoldMineResources;

		public int FishCount;
		
		public int RabbitGeneration;
		public int LionGeneration;
	}
}