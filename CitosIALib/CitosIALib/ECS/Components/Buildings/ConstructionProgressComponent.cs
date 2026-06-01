namespace CitosIALib.ECS.Components
{
	public sealed class ConstructionProgressComponent : ECSComponent
	{
		public int RequiredWood;
		public int RequiredGold;

		public int CurrentWood;
		public int CurrentGold;
	}
}