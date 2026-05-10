namespace CitosIALib.ECS.Components
{
	public class VoronoiComponent : ECSComponent
	{
		public EntityType TargetEntityType;
		public NodeType TargetNodeType;

		public bool SearchEntity;
	}
}