using System;

namespace CitosIALib.Pathfinding
{
	[Serializable]
	public struct VoronoiKey : IEquatable<VoronoiKey>
	{
		public TraversalType TraversalType;
		public VoronoiMode Mode;
		public EntityType TargetEntityType;
		public NodeType TargetNodeType;

		public bool Equals(VoronoiKey other)
		{
			return Mode == other.Mode &&
			       TraversalType == other.TraversalType &&
			       TargetEntityType == other.TargetEntityType &&
			       TargetNodeType == other.TargetNodeType;
		}

		public override int GetHashCode()
		{
			int hash = 17;
			hash = hash * 31 + Mode.GetHashCode();
			hash = hash * 31 + TraversalType.GetHashCode();
			hash = hash * 31 + TargetEntityType.GetHashCode();
			hash = hash * 31 + TargetNodeType.GetHashCode();
			return hash;
		}
	}
}