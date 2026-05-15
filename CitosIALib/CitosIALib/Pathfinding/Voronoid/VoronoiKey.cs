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
			return TraversalType == other.TraversalType &&
			       Mode == other.Mode &&
			       TargetEntityType == other.TargetEntityType &&
			       TargetNodeType == other.TargetNodeType;
		}

		public override bool Equals(object obj)
		{
			if (!(obj is VoronoiKey))
			{
				return false;
			}

			return Equals((VoronoiKey)obj);
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(
				(int)TraversalType,
				Mode,
				(int)TargetEntityType,
				(int)TargetNodeType);
		}
	}
}