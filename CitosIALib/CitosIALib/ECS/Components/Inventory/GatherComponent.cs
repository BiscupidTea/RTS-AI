namespace CitosIALib.ECS.Components
{
	public class GatherComponent: ECSComponent
	{
		public uint TargetResourceEntity;
		public uint ReservedSlotNode;
		
		public float GatherTimer;
		public int GatheredSinceLastMeal;
	}
}