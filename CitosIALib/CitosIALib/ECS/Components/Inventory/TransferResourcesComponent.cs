namespace CitosIALib.ECS.Components
{
	public sealed class TransferResourcesComponent : ECSComponent
	{
		public uint SourceInventoryEntity;
		public uint TargetInventoryEntity;

		public ResourceType ResourceType;

		public int Amount;
		
		public bool TransferAll;
		public bool Completed;
		
		public ResourceTransferMode Mode;
	}
	
	public enum ResourceTransferMode
	{
		Transfer,
		Withdraw
	}
}