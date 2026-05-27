namespace CitosIALib.ECS.Components
{
	public sealed class JobComponent : ECSComponent
	{
		public JobType Profession = JobType.None;
		public JobType CurrentAction = JobType.None;
		public uint TownCenter;
	}
}