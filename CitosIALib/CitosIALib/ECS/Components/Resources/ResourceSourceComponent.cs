namespace CitosIALib.ECS.Components
{
	public class ResourceSourceComponent : ECSComponent
	{
		public float Amount;
		
		public bool NorthSlotOccupied;
		public bool SouthSlotOccupied;
		public bool EastSlotOccupied;
		public bool WestSlotOccupied;
		
		public int NorthSlotId;
		public int SouthSlotId;
		public int EastSlotId;
		public int WestSlotId;
	}
}