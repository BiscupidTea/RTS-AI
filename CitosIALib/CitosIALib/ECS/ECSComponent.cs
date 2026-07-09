namespace CitosIALib.ECS
{
	public abstract class ECSComponent
	{
		private uint entityOwnerID = 0;
		public uint EntityOwnerId { get => entityOwnerID; set => entityOwnerID = value; }
	}
}