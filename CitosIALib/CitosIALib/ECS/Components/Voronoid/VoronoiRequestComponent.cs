using CitosIALib.Pathfinding;

namespace CitosIALib.ECS.Components
{
	public sealed class VoronoiRequestComponent : ECSComponent
	{
		public TraversalType TraversalType;
		public EntityType TargetEntityType;
		public NodeType TargetNodeType;
		public VoronoiMode Mode;
	}
}