namespace CitosIALib.ECS.Components
{
	public sealed class BrainComponent : ECSComponent
	{
		public BrainType Type;
		
		public uint OwnerEntity;
		
		public EntityType Species;
	}
}