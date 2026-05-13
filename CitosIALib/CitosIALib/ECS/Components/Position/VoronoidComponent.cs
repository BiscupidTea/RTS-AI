namespace CitosIALib.ECS.Components
{
	public sealed class VoronoiComponent : ECSComponent
	{
		public EntityType TargetEntityType;
		public NodeType TargetNodeType;

		public bool SearchEntity;
	}
}