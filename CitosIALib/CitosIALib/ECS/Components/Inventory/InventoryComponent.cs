namespace CitosIALib.ECS.Components
{
	public sealed class InventoryComponent : ECSComponent
	{
		public int Wood;
		public int Gold;
		public int Food;
		
		public int MaxWood;
		public int MaxGold;
		public int MaxFood;
	}
}