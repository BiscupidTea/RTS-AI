namespace CitosIALib.ECS.Components
{
	public sealed class JobComponent : ECSComponent
	{
		public JobType JobType = JobType.None;

		public uint TargetEntity;
		public int TargetNodeId;

		public bool Active;
	}
}