namespace CitosIALib.ECS.Components
{
	public sealed class TownCenterComponent : ECSComponent
	{
		public int CreatedVillagers;
		public int CreatedBuilders;
		public int CreatedCaravans;
		public int CreatedTowers;

		public int AssignedVillagers;
		
		public float DecisionCooldown;
	}
}