namespace CitosIALib.ECS.Components
{
	public sealed class CaravanComponent : ECSComponent
	{
		public uint CurrentRequestEntity;
		public JobType PreviousJob;
	}
}