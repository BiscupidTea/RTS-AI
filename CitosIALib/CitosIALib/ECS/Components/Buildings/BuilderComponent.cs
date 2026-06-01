namespace CitosIALib.ECS.Components
{
	public sealed class BuilderComponent : ECSComponent
	{
		public uint TargetConstructionSite;
		public float ProgressTimer;
		public float ProgressPercent;
		public float TimePerPercent;
	}
}