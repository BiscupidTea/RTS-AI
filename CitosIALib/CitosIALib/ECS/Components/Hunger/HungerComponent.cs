namespace CitosIALib.ECS.Components
{
	public sealed class HungerComponent : ECSComponent
	{
		public int currentHunger;
		public int maxHunger;
		public int consumeCost;
	}
}