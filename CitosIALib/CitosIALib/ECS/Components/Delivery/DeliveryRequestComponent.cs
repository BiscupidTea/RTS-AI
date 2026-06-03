namespace CitosIALib.ECS.Components
{
	public sealed class DeliveryRequestComponent : ECSComponent
	{
		public uint RequesterEntity;
		
		public ResourceType ResourceType;
		public int Amount;
		
		public bool Reserved;
		public bool Completed;
	}
}