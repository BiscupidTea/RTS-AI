namespace CitosIALib.ECS.Components
{
	public class ResourceAmountComponent: ECSComponent
	{
		public bool Infinite = false;
		public int CurrentAmount;
		public bool CleanUp = false;
	}
}