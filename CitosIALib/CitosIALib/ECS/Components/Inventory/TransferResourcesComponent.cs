namespace CitosIALib.ECS.Components
{
	public sealed class TransferResourcesComponent : ECSComponent
	{
		public uint SourceInventoryEntity;
		public uint TargetInventoryEntity;

		public ResourceType ResourceType;

		public int Amount;

		public bool TransferAll;
		
		public ResourceTransferMode Mode;
		
		public bool Completed;
	}
	
	public enum ResourceTransferMode
	{
		Transfer,
		Withdraw
	}
}