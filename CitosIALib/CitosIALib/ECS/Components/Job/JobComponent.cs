namespace CitosIALib.ECS.Components
{
	public sealed class JobComponent : ECSComponent
	{
		public JobType JobType = JobType.None;
		public JobType currentJobType = JobType.None;
		public uint TownCenter;
	}
}