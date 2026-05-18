using System;

namespace CitosIALib.Pathfinding
{
	[Serializable]
	public struct VoronoiKey : IEquatable<VoronoiKey>
	{
		public TraversalType TraversalType;
		public EntityType TargetEntityType;

		public bool Equals(VoronoiKey other)
		{
			return TraversalType == other.TraversalType &&
			       TargetEntityType == other.TargetEntityType;
		}

		public override int GetHashCode()
		{
			int hash = 17;

			hash = hash * 31 + TraversalType.GetHashCode();
			hash = hash * 31 + TargetEntityType.GetHashCode();

			return hash;
		}
	}
}