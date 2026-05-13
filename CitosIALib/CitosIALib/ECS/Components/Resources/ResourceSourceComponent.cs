namespace CitosIALib.ECS.Components
{
	public sealed class ResourceSourceComponent : ECSComponent
	{
		public float Amount;
		
		public bool NorthSlotOccupied;
		public bool SouthSlotOccupied;
		public bool EastSlotOccupied;
		public bool WestSlotOccupied;
		
		public uint NorthSlotId;
		public uint SouthSlotId;
		public uint EastSlotId;
		public uint WestSlotId;
	}
}