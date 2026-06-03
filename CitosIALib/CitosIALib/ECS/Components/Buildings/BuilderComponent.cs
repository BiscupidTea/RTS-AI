namespace CitosIALib.ECS.Components
{
	public sealed class BuilderComponent : ECSComponent
	{
		public uint TargetConstructionSite;
		public uint ReservedSlotNode;
		
		public float ProgressTimer;
		public float TimePerPercent;
	}
}