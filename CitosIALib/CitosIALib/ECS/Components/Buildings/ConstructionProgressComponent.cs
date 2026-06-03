namespace CitosIALib.ECS.Components
{
	public sealed class ConstructionProgressComponent : ECSComponent
	{
		public int RequiredWood;
		public int RequiredGold;
		
		public int ConsumedWood;
		public int ConsumedGold;
		
		public float ProgressPercent;
		public bool Completed;
	}
}